using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using SatisfactorySaveNet;
using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

namespace SatisfactoryLedger.World.SaveFile;

public static class SaveFileReader
{
    private const double CentimetresPerMetre = 100;

    private const int NetworkIdTheGameLeavesOut = 0;

    private const double BufferStopReachCentimetres = 300;

    private static readonly HashSet<string> ConnectorClasses =
        ["FGFactoryConnectionComponent", "FGPipeConnectionComponent", "FGPipeConnectionFactory"];

    public static SavedWorld Read(Stream save)
    {
        BodyV8 body;
        SatisfactorySave parsed;
        try
        {
            parsed = SaveFileSerializer.Instance.Deserialize(save);
            body = parsed.Body as BodyV8 ?? throw new SaveFileException("Only saves of game version 1.0 and later can be read");
        }
        catch (Exception e) when (e is not (SaveFileException or OutOfMemoryException))
        {
            throw new SaveFileException($"The file can't be read as a Satisfactory save: {e.Message}", e);
        }

        try
        {
            return Translate(parsed.Header, body);
        }
        catch (ArgumentException e)
        {
            throw new SaveFileException($"The save contains something the adapter can't translate: {e.Message}", e);
        }
    }

    private static SavedWorld Translate(Header header, BodyV8 body)
    {
        Dictionary<string, ComponentObject> byPath = [];
        foreach (ComponentObject saved in body.Levels.SelectMany(level => level.Objects))
        {
            byPath.TryAdd(saved.ObjectReference.PathName, saved);
        }

        Dictionary<int, string> fluidOfNetwork = FluidsOfPipeNetworks(byPath.Values);
        Dictionary<string, Dictionary<string, decimal>> onConveyors = ItemsOnConveyors(byPath.Values);
        List<SavedBuildable> buildables = [];
        List<Connector> connectors = [];
        Dictionary<string, int> unsupported = [];

        foreach (ActorObject actor in byPath.Values.OfType<ActorObject>())
        {
            string className = ShortName(actor.TypePath);
            if (!className.StartsWith("Build_", StringComparison.Ordinal))
            {
                continue;
            }

            var id = BuildableId.Of(actor.ObjectReference.PathName);
            List<(string Path, string Port, string? LinkedTo)> ports = PortsOf(actor, byPath);
            BuildableRole role = GameClasses.RoleOf(className);
            BuildableKind kind = GameClasses.KindOf(className);
            bool linked = ports.Any(port => port.LinkedTo is not null);
            bool stationUnloads = role is BuildableRole.Station
                && ports.Any(port => port.LinkedTo is not null && GameClasses.DirectionOf(port.Port, className) == Port.Out);
            string? inventory = GameClasses.StockInventoryOf(className);
            IReadOnlySet<string>? burns = GameClasses.FuelInventoryOf(className) is { } fuelInventory
                ? StockOf(actor, fuelInventory, byPath).Keys.ToHashSet(StringComparer.Ordinal)
                : null;

            SavedBuildable? buildable = role switch
            {
                BuildableRole.Machine => new SavedMachine(id, className, ShortNameOrNull(ObjectPath(actor, "mCurrentRecipe")),
                    ClockSpeedOf(actor), (decimal?)Float(actor, "mCurrentProductionBoost") ?? 1m)
                {
                    InputContents = InventoryOf(actor, "mInputInventory", byPath),
                    OutputContents = InventoryOf(actor, "mOutputInventory", byPath),
                },
                BuildableRole.Provider => new SavedProvider(id, className, ShortNameOrNull(ObjectPath(actor, "mExtractableResource")),
                    ClockSpeedOf(actor), GameClasses.FixedResourceOf(className)),
                BuildableRole.Consumer => new SavedConsumer(id, className)
                {
                    Fuel = ShortNameOrNull(ObjectPath(actor, "mCurrentFuelClass")),
                    ClockSpeed = kind == BuildableKind.Generator ? ClockSpeedOf(actor) : null,
                    TakesLeftoversOnly = kind == BuildableKind.Uploader,
                    FuelContents = kind == BuildableKind.Generator ? InventoryOf(actor, "mFuelInventory", byPath) : null,
                },
                BuildableRole.Station when stationUnloads => new SavedProvider(id, className, Node: null, ClockSpeed.Percent(100))
                {
                    Stock = StockOf(actor, inventory!, byPath, GameClasses.StocksLitres(className)),
                    Burns = burns,
                },
                BuildableRole.Station when linked => new SavedConsumer(id, className)
                {
                    Burns = burns,
                    Stock = GameClasses.LoadingInventoryOf(className) is { } loading
                        ? StockOf(actor, loading, byPath, GameClasses.StocksLitres(className))
                        : null,
                },
                BuildableRole.Logistics => new SavedLogistics(id, className, GameClasses.LogisticsKindOf(className), SortRulesOf(actor), InputPrioritiesOf(actor))
                {
                    Curve = GameClasses.LogisticsKindOf(className) == LogisticsKind.Lift ? LiftCurveOf(actor) : CurveOf(actor),
                    LooseEnds = GameClasses.LogisticsKindOf(className) is LogisticsKind.Belt or LogisticsKind.Lift or LogisticsKind.Pipe
                        ? ports.Count(port => port.LinkedTo is null)
                        : 0,
                    Contents = GameClasses.LogisticsKindOf(className) is LogisticsKind.Pipe or LogisticsKind.PipeJunction
                        ? FluidStockOf(actor, byPath, fluidOfNetwork)
                        : onConveyors.GetValueOrDefault(actor.ObjectReference.PathName) ?? InventoryOf(actor, "mBufferInventory", byPath),
                    PumpsInto = GameClasses.IsPump(className) || GameClasses.IsValve(className) ? PumpOutletOf(ports) : null,
                    HasPowerConnection = GameClasses.IsPump(className) ? HasPowerLine(actor, byPath) : null,
                    FlowLimit = GameClasses.IsValve(className) && Float(actor, "mUserFlowLimit") is float limit and >= 0 ? (decimal)limit : null,
                    Stock = GameClasses.LogisticsKindOf(className) == LogisticsKind.FluidBuffer
                        ? FluidStockOf(actor, byPath, fluidOfNetwork)
                        : inventory is null ? null : StockOf(actor, inventory, byPath),
                },
                _ => null,
            };

            if (buildable is not null)
            {
                buildables.Add(buildable with
                {
                    Position = new SavedPosition(actor.Position.X, actor.Position.Y, actor.Position.Z),
                    Yaw = YawOf(actor.Rotation),
                    Drone = GameClasses.IsDronePort(className) ? DroneRouteOf(actor, byPath) : null,
                });
                connectors.AddRange(ports.Select(port =>
                    new Connector(id, port.Path, GameClasses.DirectionOf(port.Port, className), port.LinkedTo, GameClasses.PortIndexOf(port.Port, className))));
            }
            else if (role is BuildableRole.Unsupported || linked)
            {
                unsupported[className] = unsupported.GetValueOrDefault(className) + 1;
                connectors.AddRange(ports.Select(port => new Connector(id, port.Path, Port.Undirected, port.LinkedTo)));
            }
        }

        HashSet<BuildableId> inWorld = [.. buildables.Select(buildable => buildable.Id)];
        HashSet<BuildableId> fluidBuffers = [.. buildables.OfType<SavedLogistics>().Where(logistics => logistics.Kind == LogisticsKind.FluidBuffer).Select(logistics => logistics.Id)];
        Wiring wiring = ConnectionBuilder.Build(connectors, inWorld, fluidBuffers);
        buildables.AddRange(wiring.PipeNetworks.Select(network => new SavedLogistics(network.Hub, GameClasses.PipeNetworkClass, LogisticsKind.PipeNetwork)));
        return new SavedWorld(
            new SaveInfo(header.SessionName, header.BuildVersion, header.SaveDateTimeUtc),
            buildables,
            wiring.Connections,
            [.. unsupported.OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => new UnsupportedBuildables(entry.Key, entry.Value))])
        {
            DepotStock = DepotStockOf(byPath.Values),
            PipeLinks = wiring.PipeLinks,
            Signs = SignsOf(byPath.Values),
            Rails = RailsOf(byPath),
            VehiclePaths = VehiclePathsFromSave.Of(byPath),
        };
    }

    internal static SavedRails RailsOf(Dictionary<string, ComponentObject> byPath)
    {
        List<ActorObject> tracks = [.. byPath.Values.OfType<ActorObject>().Where(actor => RailClasses.IsTrack(ShortName(actor.TypePath)))];
        HashSet<string> trackPaths = new(tracks.Select(track => track.ObjectReference.PathName), StringComparer.Ordinal);
        TrackEnd? EndOf(string connection) =>
            connection.LastIndexOf('.') is var dot and > 0
            && trackPaths.Contains(connection[..dot])
            && RailClasses.TrackEndIndexOf(connection[(dot + 1)..]) is { } index
                ? new TrackEnd(BuildableId.Of(connection[..dot]), index)
                : null;

        HashSet<(string, string)> seen = [];
        List<TrackJoin> joins = [];
        IReadOnlyList<string> JoinedTo(ComponentObject connection) =>
            connection.Properties.OfType<ArrayProperty>()
                .FirstOrDefault(property => property.Name == "mConnectedComponents")?.Property is ArrayObjectProperty connected
                ? [.. connected.Values.Select(reference => reference.PathName)]
                : [];

        foreach ((ComponentObject connection, IReadOnlyList<string> joined) in tracks
            .SelectMany(track => track.Components)
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Where(component => RailClasses.IsTrackConnection(ShortName(component.TypePath)))
            .Select(connection => (Connection: connection, Joined: JoinedTo(connection)))
            .OrderByDescending(connection => connection.Joined.Count > 1))
        {
            string own = connection.ObjectReference.PathName;
            foreach (string other in joined)
            {
                if (EndOf(own) is { } a && EndOf(other) is { } b
                    && seen.Add(string.CompareOrdinal(own, other) < 0 ? (own, other) : (other, own)))
                {
                    joins.Add(new TrackJoin(a, b));
                }
            }
        }

        IEnumerable<TrackEnd> EndsOf(ActorObject signal, string property) =>
            signal.Properties.OfType<ArrayProperty>().FirstOrDefault(candidate => candidate.Name == property)?.Property is ArrayObjectProperty connections
                ? connections.Values.Select(reference => EndOf(reference.PathName)).OfType<TrackEnd>()
                : [];

        List<SavedTrack> savedTracks = [.. tracks.Select(track => new SavedTrack(BuildableId.Of(track.ObjectReference.PathName), CurveOf(track) ?? []))];
        return new SavedRails(savedTracks, joins)
        {
            Stations = StationsOf(byPath),
            BufferStops = BufferStopsOf(byPath, savedTracks, joins, EndOf),
            Trains = TrainsOf(byPath),
            Signals =
            [
                .. byPath.Values.OfType<ActorObject>()
                    .Select(actor => (Actor: actor, Kind: RailClasses.SignalKindOf(ShortName(actor.TypePath))))
                    .Where(signal => signal.Kind is not null)
                    .Select(signal => new Signal(
                        BuildableId.Of(signal.Actor.ObjectReference.PathName),
                        signal.Kind!.Value,
                        [.. EndsOf(signal.Actor, "mGuardedConnections")],
                        [.. EndsOf(signal.Actor, "mObservedConnections")],
                        signal.Actor.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsBiDirectional" && property.Value != 0))
                    {
                        StandsAt = new PointInMetres(signal.Actor.Position.X / CentimetresPerMetre, signal.Actor.Position.Y / CentimetresPerMetre, signal.Actor.Position.Z / CentimetresPerMetre),
                    }),
            ],
        };
    }

    private static List<TrainStation> StationsOf(Dictionary<string, ComponentObject> byPath)
    {
        Dictionary<string, (string Identifier, string Name)> namedBy = byPath.Values
            .Where(saved => RailClasses.IsTrainStationIdentifier(ShortName(saved.TypePath)))
            .Select(identifier => (
                Station: ObjectPath(identifier, "mStation"),
                Identifier: identifier.ObjectReference.PathName,
                Name: identifier.Properties.OfType<TextProperty>().FirstOrDefault(property => property.Name == "mStationName")?.Value ?? ""))
            .Where(identifier => !string.IsNullOrEmpty(identifier.Station))
            .GroupBy(identifier => identifier.Station!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => (group.First().Identifier, group.First().Name), StringComparer.Ordinal);

        List<string> PlatformConnectionsOf(ActorObject actor) =>
        [
            .. actor.Components
                .Select(reference => byPath.GetValueOrDefault(reference.PathName))
                .OfType<ComponentObject>()
                .Where(component => RailClasses.IsPlatformConnection(ShortName(component.TypePath)))
                .Select(component => component.ObjectReference.PathName)
                .Order(StringComparer.Ordinal),
        ];

        string? ConnectedTo(string connection) =>
            byPath.GetValueOrDefault(connection) is { } component && ObjectPath(component, "mConnectedTo") is { Length: > 0 } other ? other : null;

        List<Platform> RowOf(ActorObject station)
        {
            HashSet<string> placed = [station.ObjectReference.PathName];
            List<Platform> row = [];
            foreach (string start in PlatformConnectionsOf(station))
            {
                for (string? next = ConnectedTo(start); next is not null;)
                {
                    string owner = next[..next.LastIndexOf('.')];
                    if (!placed.Add(owner)
                        || byPath.GetValueOrDefault(owner) is not ActorObject platform
                        || RailClasses.PlatformKindOf(ShortName(platform.TypePath)) is not { } kind
                        || ObjectPath(platform, "mRailroadTrack") is not { Length: > 0 } track)
                    {
                        break;
                    }

                    row.Add(new Platform(BuildableId.Of(owner), kind, BuildableId.Of(track), FacingOf(platform)) { ClassName = ShortName(platform.TypePath) });
                    string arrivedAt = next;
                    next = PlatformConnectionsOf(platform).Where(connection => connection != arrivedAt).Select(ConnectedTo).FirstOrDefault();
                }
            }

            return row;
        }

        return
        [
            .. byPath.Values.OfType<ActorObject>()
                .Where(actor => RailClasses.IsTrainStation(ShortName(actor.TypePath)))
                .Select(actor => (Actor: actor, Track: ObjectPath(actor, "mRailroadTrack")))
                .Where(station => !string.IsNullOrEmpty(station.Track))
                .Select(station =>
                {
                    string path = station.Actor.ObjectReference.PathName;
                    (string Identifier, string Name)? named = namedBy.TryGetValue(path, out var found) ? found : null;
                    return new TrainStation(BuildableId.Of(path), named?.Name ?? "", BuildableId.Of(station.Track!), FacingOf(station.Actor), RowOf(station.Actor))
                    {
                        Identifier = named is { } identifier ? BuildableId.Of(identifier.Identifier) : null,
                        ClassName = ShortName(station.Actor.TypePath),
                    };
                }),
        ];
    }

    private static List<Train> TrainsOf(Dictionary<string, ComponentObject> byPath)
    {
        List<Vehicle> VehiclesFrom(string? first)
        {
            List<Vehicle> vehicles = [];
            HashSet<string> placed = [];
            for (string? next = first; next is { Length: > 0 } && placed.Add(next);)
            {
                if (byPath.GetValueOrDefault(next) is not { } vehicle || RailClasses.VehicleKindOf(ShortName(vehicle.TypePath)) is not { } kind)
                {
                    break;
                }

                vehicles.Add(new Vehicle(
                    BuildableId.Of(next),
                    kind,
                    vehicle.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsOrientationReversed" && property.Value != 0)));
                next = vehicle.ExtraData is LocomotiveData coupled
                    ? new[] { coupled.Previous.PathName, coupled.Next.PathName }.FirstOrDefault(neighbour => !string.IsNullOrEmpty(neighbour) && !placed.Contains(neighbour))
                    : null;
            }

            return vehicles;
        }

        List<BuildableId> StopsOf(string? timetable) =>
            timetable is not null
            && byPath.GetValueOrDefault(timetable) is { } table
            && table.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mStops")?.Property is ArrayStructProperty stops
                ? [.. stops.Values.OfType<ArrayProperties>().Select(stop => stop.Values.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "Station")?.Value.PathName).OfType<string>().Where(station => station.Length > 0).Select(BuildableId.Of)]
                : [];

        return
        [
            .. byPath.Values
                .Where(saved => RailClasses.IsTrain(ShortName(saved.TypePath)))
                .Select(train => new Train(
                    BuildableId.Of(train.ObjectReference.PathName),
                    train.Properties.OfType<TextProperty>().FirstOrDefault(property => property.Name == "mTrainName")?.Value ?? "",
                    VehiclesFrom(ObjectPath(train, "FirstVehicle")),
                    StopsOf(ObjectPath(train, "TimeTable"))))
                .OrderBy(train => train.Name, StringComparer.Ordinal)
                .ThenBy(train => train.Id.Id, StringComparer.Ordinal),
        ];
    }

    private static PointInMetres FacingOf(ActorObject actor)
    {
        SavedPosition ahead = Rotate(actor.Rotation, new SavedPosition(1, 0, 0));
        double length = Math.Sqrt((ahead.X * ahead.X) + (ahead.Y * ahead.Y));
        return length == 0 ? new PointInMetres(1, 0, 0) : new PointInMetres(Math.Round(ahead.X / length, 3), Math.Round(ahead.Y / length, 3), 0);
    }

    private static List<BufferStop> BufferStopsOf(
        Dictionary<string, ComponentObject> byPath,
        List<SavedTrack> tracks,
        List<TrackJoin> joins,
        Func<string, TrackEnd?> endOf)
    {
        HashSet<TrackEnd> joined = [.. joins.SelectMany(join => new[] { join.A, join.B })];
        List<(TrackEnd End, SavedPosition At)> freeEnds =
        [
            .. tracks.Where(track => track.Curve.Count > 0).SelectMany(track => new[]
            {
                (End: new TrackEnd(track.Id, 0), At: track.Curve[0].Location),
                (End: new TrackEnd(track.Id, 1), At: track.Curve[^1].Location),
            }).Where(end => !joined.Contains(end.End)),
        ];

        TrackEnd? NearestFreeEnd(ActorObject stop) => freeEnds
            .Select(end => (end.End, Distance: Math.Sqrt(Math.Pow(end.At.X - stop.Position.X, 2) + Math.Pow(end.At.Y - stop.Position.Y, 2) + Math.Pow(end.At.Z - stop.Position.Z, 2))))
            .Where(end => end.Distance <= BufferStopReachCentimetres)
            .OrderBy(end => end.Distance)
            .Select(end => end.End)
            .FirstOrDefault();

        TrackEnd? ClosedEnd(ActorObject stop) => stop.Components
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Where(component => RailClasses.IsTrackConnection(ShortName(component.TypePath)))
            .SelectMany(component => component.Properties.OfType<ArrayProperty>()
                .FirstOrDefault(property => property.Name == "mConnectedComponents")?.Property is ArrayObjectProperty connected
                    ? connected.Values.Select(reference => endOf(reference.PathName))
                    : [])
            .OfType<TrackEnd>()
            .FirstOrDefault();

        return
        [
            .. byPath.Values.OfType<ActorObject>()
                .Where(actor => RailClasses.IsBufferStop(ShortName(actor.TypePath)))
                .Select(stop => (Stop: stop, End: ClosedEnd(stop) ?? NearestFreeEnd(stop)))
                .Where(stop => stop.End is not null)
                .Select(stop => new BufferStop(BuildableId.Of(stop.Stop.ObjectReference.PathName), stop.End!)),
        ];
    }

    private static List<SavedSign> SignsOf(IEnumerable<ComponentObject> objects)
    {
        List<SavedSign> signs = [];
        foreach (ActorObject actor in objects.OfType<ActorObject>())
        {
            if (actor.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mPrefabTextElementSaveData")?.Property
                is not ArrayStructProperty elements)
            {
                continue;
            }

            List<(string? Name, string? Text)> texts =
            [
                .. elements.Values.OfType<ArrayProperties>().Select(element => (
                    element.Values.OfType<StrProperty>().FirstOrDefault(property => property.Name == "ElementName")?.Value,
                    element.Values.OfType<StrProperty>().FirstOrDefault(property => property.Name == "Text")?.Value)),
            ];
            string text = texts.FirstOrDefault(element => element.Name == "Name").Text
                ?? string.Join(" / ", texts.Select(element => element.Text).Where(value => !string.IsNullOrWhiteSpace(value)));
            if (!string.IsNullOrWhiteSpace(text))
            {
                signs.Add(new SavedSign(text.Trim(), new SavedPosition(actor.Position.X, actor.Position.Y, actor.Position.Z)));
            }
        }

        return signs;
    }

    private static Dictionary<string, decimal> DepotStockOf(IEnumerable<ComponentObject> objects)
    {
        Dictionary<string, decimal> stock = new(StringComparer.Ordinal);
        ActorObject? subsystem = objects.OfType<ActorObject>().FirstOrDefault(actor => ShortName(actor.TypePath) == "FGCentralStorageSubsystem");
        if (subsystem?.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mStoredItems")?.Property is not ArrayStructProperty stored)
        {
            return stock;
        }

        foreach (ArrayProperties entry in stored.Values.OfType<ArrayProperties>())
        {
            if (entry.Values.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "ItemClass")?.Value?.PathName is { Length: > 0 } path
                && entry.Values.OfType<IntProperty>().FirstOrDefault(property => property.Name == "Amount")?.Value is int amount and > 0)
            {
                string item = ShortName(path);
                stock[item] = stock.GetValueOrDefault(item) + amount;
            }
        }

        return stock;
    }

    private static List<(string Path, string Port, string? LinkedTo)> PortsOf(ActorObject actor, Dictionary<string, ComponentObject> byPath) =>
    [
        .. actor.Components
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Where(component => ConnectorClasses.Contains(ShortName(component.TypePath)))
            .Select(component => (
                Path: component.ObjectReference.PathName,
                Port: ShortName(component.ObjectReference.PathName),
                LinkedTo: ObjectPath(component, "mConnectedComponent")))
            .Where(port => !IsSnapPointThatCarriesNothing(port.Port))
    ];

    private static bool IsSnapPointThatCarriesNothing(string port) => port.StartsWith("SnapOnly", StringComparison.Ordinal);

    private static List<int>? InputPrioritiesOf(ActorObject actor) =>
        actor.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mInputPriorities")?.Property is ArrayIntProperty priorities
            ? [.. priorities.Values]
            : null;

    private static Dictionary<int, string> FluidsOfPipeNetworks(IEnumerable<ComponentObject> objects)
    {
        Dictionary<int, string> fluids = [];
        foreach (ComponentObject network in objects.Where(saved => saved.TypePath.EndsWith(".FGPipeNetwork", StringComparison.Ordinal)))
        {
            int id = network.Properties.OfType<IntProperty>().FirstOrDefault(property => property.Name == "mPipeNetworkID")?.Value ?? NetworkIdTheGameLeavesOut;
            string? fluid = ObjectPath(network, "mFluidDescriptor");
            if (!string.IsNullOrEmpty(fluid))
            {
                fluids[id] = ShortName(fluid);
            }
        }

        return fluids;
    }

    private static BuildableId? PumpOutletOf(List<(string Path, string Port, string? LinkedTo)> ports) =>
        ports.FirstOrDefault(port => port.Port == GameClasses.PumpOutletPort).LinkedTo is { } linked
            ? BuildableId.Of(linked[..linked.LastIndexOf('.')])
            : null;

    private static bool HasPowerLine(ActorObject actor, Dictionary<string, ComponentObject> byPath) =>
        actor.Components
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Where(component => ShortName(component.TypePath) == "FGPowerConnectionComponent")
            .Any(component => component.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mWires")?.Property
                is ArrayObjectProperty { Values.Count: > 0 });

    private static Dictionary<string, decimal> FluidStockOf(ActorObject actor, Dictionary<string, ComponentObject> byPath, Dictionary<int, string> fluidOfNetwork)
    {
        float content = actor.Properties.OfType<StructProperty>().FirstOrDefault(property => property.Name == "mFluidBox")?.Value is FluidBox box ? box.Value : 0;
        int? network = actor.Components
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Select(component => component.Properties.OfType<IntProperty>().FirstOrDefault(property => property.Name == "mPipeNetworkID")?.Value)
            .FirstOrDefault(id => id is not null);

        return content > 0 && network is not null && fluidOfNetwork.TryGetValue(network.Value, out string? fluid)
            ? new Dictionary<string, decimal>(StringComparer.Ordinal) { [fluid] = Math.Round((decimal)content, 3) }
            : new Dictionary<string, decimal>(StringComparer.Ordinal);
    }

    internal static List<SavedCurvePoint>? CurveOf(ActorObject actor, string property = "mSplineData")
    {
        if (actor.Properties.OfType<ArrayProperty>().FirstOrDefault(saved => saved.Name == property)?.Property is not ArrayStructProperty spline)
        {
            return null;
        }

        SavedPosition Vector(ArrayProperties point, string name) =>
            point.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == name)?.Value is VectorD { Value: var v }
                ? Rotate(actor.Rotation, new SavedPosition(v.X, v.Y, v.Z))
                : new SavedPosition(0, 0, 0);

        return
        [
            .. spline.Values.OfType<ArrayProperties>().Select(point =>
            {
                SavedPosition local = Vector(point, "Location");
                return new SavedCurvePoint(
                    new SavedPosition(actor.Position.X + local.X, actor.Position.Y + local.Y, actor.Position.Z + local.Z),
                    Vector(point, "ArriveTangent"),
                    Vector(point, "LeaveTangent"));
            })
        ];
    }

    private static List<SavedCurvePoint>? LiftCurveOf(ActorObject actor)
    {
        if (actor.Properties.OfType<StructProperty>().FirstOrDefault(property => property.Name == "mTopTransform")?.Value is not ArrayProperties top
            || top.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == "Translation")?.Value is not VectorD { Value: var translation })
        {
            return null;
        }

        SavedPosition up = Rotate(actor.Rotation, new SavedPosition(translation.X, translation.Y, translation.Z));
        var none = new SavedPosition(0, 0, 0);
        return
        [
            new SavedCurvePoint(new SavedPosition(actor.Position.X, actor.Position.Y, actor.Position.Z), none, none),
            new SavedCurvePoint(new SavedPosition(actor.Position.X + up.X, actor.Position.Y + up.Y, actor.Position.Z + up.Z), none, none),
        ];
    }

    internal static double YawOf(SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4 q) =>
        Math.Atan2(2 * (((double)q.W * q.Z) + ((double)q.X * q.Y)), 1 - (2 * (((double)q.Y * q.Y) + ((double)q.Z * q.Z)))) * 180 / Math.PI;

    internal static SavedPosition Rotate(SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4 q, SavedPosition v)
    {
        (double x, double y, double z, double w) = (q.X, q.Y, q.Z, q.W);
        (double cx, double cy, double cz) = (y * v.Z - z * v.Y, z * v.X - x * v.Z, x * v.Y - y * v.X);
        (double ccx, double ccy, double ccz) = (y * cz - z * cy, z * cx - x * cz, x * cy - y * cx);
        return new SavedPosition(v.X + 2 * (w * cx + ccx), v.Y + 2 * (w * cy + ccy), v.Z + 2 * (w * cz + ccz));
    }

    private static List<SortRule>? SortRulesOf(ActorObject actor)
    {
        if (actor.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mSortRules")?.Property is not ArrayStructProperty rules)
        {
            return null;
        }

        return
        [
            .. rules.Values.OfType<ArrayProperties>().Select(rule => GameClasses.SortRuleOf(
                rule.Values.OfType<IntProperty>().FirstOrDefault(property => property.Name == "OutputIndex")?.Value ?? 0,
                ShortName(rule.Values.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "ItemClass")?.Value.PathName ?? "Desc_None_C")))
        ];
    }

    private static Dictionary<string, decimal> StockOf(ActorObject actor, string inventory, Dictionary<string, ComponentObject> byPath, bool litres = false) =>
        ItemsIn(byPath.GetValueOrDefault($"{actor.ObjectReference.PathName}.{inventory}"), litres);

    private static Dictionary<string, decimal>? InventoryOf(ActorObject actor, string property, Dictionary<string, ComponentObject> byPath) =>
        ObjectPath(actor, property) is { } path ? ItemsIn(byPath.GetValueOrDefault(path)) : null;

    private static Dictionary<string, decimal> ItemsIn(ComponentObject? component, bool litres = false)
    {
        Dictionary<string, decimal> stock = new(StringComparer.Ordinal);
        var stacks = component?.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mInventoryStacks")?.Property
            as ArrayStructProperty;

        foreach (ArrayProperties stack in stacks?.Values.OfType<ArrayProperties>() ?? [])
        {
            if (stack.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == "Item")?.Value is InventoryItem { ItemType.Length: > 0 } item
                && item.ExtraProperty is IntProperty { Value: > 0 } count)
            {
                string itemId = ShortName(item.ItemType);
                stock[itemId] = stock.GetValueOrDefault(itemId) + (litres ? count.Value / 1000m : count.Value);
            }
        }

        return stock;
    }

    private static Dictionary<string, Dictionary<string, decimal>> ItemsOnConveyors(IEnumerable<ComponentObject> saved)
    {
        Dictionary<string, Dictionary<string, decimal>> onConveyors = new(StringComparer.Ordinal);
        foreach (var chain in saved.Select(component => component.ExtraData).OfType<SatisfactorySaveNet.Abstracts.Extra.ConveyorChainActor>())
        {
            List<Item> items = [.. chain.Items];
            int ring = chain.NumberItems;
            foreach (var conveyor in chain.ConveyorActors)
            {
                Dictionary<string, decimal> contents = new(StringComparer.Ordinal);
                if (conveyor.FirstItemIndex >= 0 && conveyor.LastItemIndex >= 0 && ring > 0)
                {
                    int count = ((conveyor.LastItemIndex - conveyor.FirstItemIndex + ring) % ring) + 1;
                    for (int i = 0; i < count; i++)
                    {
                        int fromHead = (conveyor.FirstItemIndex + i - chain.HeadItemIndex + ring) % ring;
                        if (fromHead < items.Count)
                        {
                            string item = ShortName(items[fromHead].Name.PathName);
                            contents[item] = contents.GetValueOrDefault(item) + 1;
                        }
                    }
                }

                onConveyors[conveyor.ConveyorBase.PathName] = contents;
            }
        }

        return onConveyors;
    }

    private static SavedDroneRoute? DroneRouteOf(ActorObject port, Dictionary<string, ComponentObject> byPath)
    {
        if (ObjectPath(port, "mStationDrone") is null
            || ObjectPath(port, "mInfo") is not { } infoPath || !byPath.TryGetValue(infoPath, out ComponentObject? info))
        {
            return null;
        }

        ActorObject? paired = ObjectPath(info, "mPairedStation") is { } pairedInfoPath
            && byPath.TryGetValue(pairedInfoPath, out ComponentObject? pairedInfo)
            && ObjectPath(pairedInfo, "mStation") is { } pairedPath
            && byPath.TryGetValue(pairedPath, out ComponentObject? pairedPort)
                ? pairedPort as ActorObject
                : null;
        List<float> trips = info.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mLatestDroneTrips")?.Property
            is ArrayStructProperty { Values: var values }
                ? [.. values.OfType<ArrayProperties>()
                    .Select(trip => trip.Values.OfType<FloatProperty>().FirstOrDefault(property => property.Name == "TripDuration")?.Value)
                    .OfType<float>()]
                : [];

        return DroneRoutes.Of(
            new SavedPosition(port.Position.X, port.Position.Y, port.Position.Z),
            paired is null ? null : (BuildableId.Of(paired.ObjectReference.PathName), new SavedPosition(paired.Position.X, paired.Position.Y, paired.Position.Z)),
            trips);
    }

    private static ClockSpeed ClockSpeedOf(ComponentObject buildable)
    {
        float? potential = Float(buildable, "mCurrentPotential");
        return potential is null ? ClockSpeed.Percent(100) : ClockSpeed.Percent(Math.Round((decimal)potential.Value * 100, 4));
    }

    private static float? Float(ComponentObject saved, string name) =>
        saved.Properties.OfType<FloatProperty>().FirstOrDefault(property => property.Name == name)?.Value;

    private static string? ObjectPath(ComponentObject saved, string name) =>
        saved.Properties.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == name)?.Value.PathName;

    private static string ShortName(string path) => path[(path.LastIndexOf('.') + 1)..];

    private static string? ShortNameOrNull(string? path) => path is null ? null : ShortName(path);
}
