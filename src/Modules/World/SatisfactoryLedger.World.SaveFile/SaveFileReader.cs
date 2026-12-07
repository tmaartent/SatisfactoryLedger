using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;

using SatisfactorySaveNet;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

namespace SatisfactoryLedger.World.SaveFile;

/// <summary>
/// Reads a save file into a <see cref="SavedWorld"/> (ADR-0013). This is the only code that uses the SatisfactorySaveNet
/// library: its types never leave this class, and its errors leave as a <see cref="SaveFileException"/>.
/// </summary>
public static class SaveFileReader
{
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
        // The library throws its own exceptions, but also plain ones (EndOfStreamException, NotSupportedException).
        // At this boundary, any failure to parse means the same thing: this file can't be read as a save.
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
            // Only for stations: an unknown building may have ports the adapter can't give a direction.
            bool unloads = role is BuildableRole.Station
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
                    // BR-A8: a generator burns the fuel in it; the save names it, and leaves it out when the slot is empty.
                    Fuel = ShortNameOrNull(ObjectPath(actor, "mCurrentFuelClass")),
                    ClockSpeed = kind == BuildableKind.Generator ? ClockSpeedOf(actor) : null,
                    TakesLeftoversOnly = kind == BuildableKind.Uploader,
                    // BR-A17: what it holds of its fuel; a stock that lasts counts as supplied.
                    FuelContents = kind == BuildableKind.Generator ? InventoryOf(actor, "mFuelInventory", byPath) : null,
                },
                // BR-W1, BR-W8: belts leaving a station's outputs make it unload; belts into its inputs only, load.
                BuildableRole.Station when unloads => new SavedProvider(id, className, Node: null, ClockSpeed.Percent(100))
                {
                    Stock = StockOf(actor, inventory!, byPath, GameClasses.StocksLitres(className)),
                    Burns = burns,
                },
                // BR-A7: a station that loads holds what's loaded onto it until it's full.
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
                // Not in the world, but its ports stay, so the links pointing at it can still be checked.
                unsupported[className] = unsupported.GetValueOrDefault(className) + 1;
                connectors.AddRange(ports.Select(port => new Connector(id, port.Path, Port.Undirected, port.LinkedTo)));
            }
        }

        HashSet<BuildableId> inWorld = [.. buildables.Select(buildable => buildable.Id)];
        HashSet<BuildableId> fluidBuffers = [.. buildables.OfType<SavedLogistics>().Where(logistics => logistics.Kind == LogisticsKind.FluidBuffer).Select(logistics => logistics.Id)];
        Wiring wiring = ConnectionBuilder.Build(connectors, inWorld, fluidBuffers);
        // BR-A6: each pipe network is one hub; it stands nowhere, so the map doesn't draw it.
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
        };
    }

    /// <summary>
    /// The signs and their text: a sign's layout has text elements (<c>mPrefabTextElementSaveData</c>), each an
    /// <c>ElementName</c> and a <c>Text</c>. The one named <c>Name</c> is the sign's main line; a layout without it gives
    /// its texts joined. A sign without text is left out.
    /// </summary>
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

    /// <summary>
    /// BR-A7: what the dimensional depot holds, per item class name: the central storage subsystem's <c>mStoredItems</c>,
    /// each an <c>ItemClass</c> and an <c>Amount</c>. Empty when the world has no depot.
    /// </summary>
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

    /// <summary>The belt and pipe ports of a buildable: <c>…Build_SmelterMk1_C_123.Input0</c>, and what each is linked to.</summary>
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
            // Snap points hold up belts and pipes; they don't carry anything.
            .Where(port => !port.Port.StartsWith("SnapOnly", StringComparison.Ordinal))
    ];

    /// <summary>A priority merger's priority per input (<c>mInputPriorities</c>); null for a plain merger.</summary>
    private static List<int>? InputPrioritiesOf(ActorObject actor) =>
        actor.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mInputPriorities")?.Property is ArrayIntProperty priorities
            ? [.. priorities.Values]
            : null;

    /// <summary>Which fluid each pipe network holds: <c>FGPipeNetwork</c> objects store their id and fluid.</summary>
    private static Dictionary<int, string> FluidsOfPipeNetworks(IEnumerable<ComponentObject> objects)
    {
        Dictionary<int, string> fluids = [];
        foreach (ComponentObject network in objects.Where(saved => saved.TypePath.EndsWith(".FGPipeNetwork", StringComparison.Ordinal)))
        {
            // The game leaves a property out when it holds its default, so the network numbered 0 has no id at all.
            int id = network.Properties.OfType<IntProperty>().FirstOrDefault(property => property.Name == "mPipeNetworkID")?.Value ?? 0;
            string? fluid = ObjectPath(network, "mFluidDescriptor");
            if (!string.IsNullOrEmpty(fluid))
            {
                fluids[id] = ShortName(fluid);
            }
        }

        return fluids;
    }

    /// <summary>
    /// What a pump pushes into (BR-A22): what its <c>Connection1</c> is linked to. In a save of the owner's, 199 pumps had a
    /// fluid extractor on the side of <c>Connection0</c> and machines on that of <c>Connection1</c>; 16 the other way round.
    /// Null when it's linked to nothing.
    /// </summary>
    private static BuildableId? PumpOutletOf(List<(string Path, string Port, string? LinkedTo)> ports) =>
        ports.FirstOrDefault(port => port.Port == GameClasses.PumpOutletPort).LinkedTo is { } linked
            ? BuildableId.Of(linked[..linked.LastIndexOf('.')])
            : null;

    /// <summary>
    /// Whether a power line is wired to a building: its <c>FGPowerConnectionComponent</c> lists one in <c>mWires</c>. In
    /// the owner's save 329 pumps had the component; one without a line has no <c>mWires</c> at all.
    /// </summary>
    private static bool HasPowerLine(ActorObject actor, Dictionary<string, ComponentObject> byPath) =>
        actor.Components
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Where(component => ShortName(component.TypePath) == "FGPowerConnectionComponent")
            .Any(component => component.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mWires")?.Property
                is ArrayObjectProperty { Values.Count: > 0 });

    /// <summary>
    /// What a fluid buffer, pipe, pump or junction holds: its <c>mFluidBox</c>, in m³, of the fluid of the pipe network
    /// its ends are on. Empty when it holds nothing or the network's fluid isn't known.
    /// </summary>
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

    /// <summary>
    /// A belt's or pipe's curve (<c>mSplineData</c>), from the belt's own coordinates into the world's: turned by its
    /// rotation and moved to where it stands. Null when it has none, as a splitter or lift.
    /// </summary>
    private static List<SavedCurvePoint>? CurveOf(ActorObject actor)
    {
        if (actor.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mSplineData")?.Property is not ArrayStructProperty spline)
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

    /// <summary>
    /// A lift as a straight curve: from where it stands to its top (<c>mTopTransform</c>, in the lift's own coordinates).
    /// No tangents, so the curve is the straight line between them. Null when the save doesn't say where its top is.
    /// </summary>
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

    /// <summary>The turn about the vertical axis of the quaternion <paramref name="q"/>, in degrees.</summary>
    internal static double YawOf(SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4 q) =>
        Math.Atan2(2 * (((double)q.W * q.Z) + ((double)q.X * q.Y)), 1 - (2 * (((double)q.Y * q.Y) + ((double)q.Z * q.Z)))) * 180 / Math.PI;

    /// <summary>Turns <paramref name="v"/> by the quaternion <paramref name="q"/>: v + 2w(q×v) + 2q×(q×v).</summary>
    internal static SavedPosition Rotate(SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4 q, SavedPosition v)
    {
        (double x, double y, double z, double w) = (q.X, q.Y, q.Z, q.W);
        (double cx, double cy, double cz) = (y * v.Z - z * v.Y, z * v.X - x * v.Z, x * v.Y - y * v.X);
        (double ccx, double ccy, double ccz) = (y * cz - z * cy, z * cx - x * cz, x * cy - y * cx);
        return new SavedPosition(v.X + 2 * (w * cx + ccx), v.Y + 2 * (w * cy + ccy), v.Z + 2 * (w * cz + ccz));
    }

    /// <summary>A smart or programmable splitter's rules (<c>mSortRules</c>); null when it has none, as a plain splitter.</summary>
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

    /// <summary>
    /// What one inventory of a buildable holds, per item: its stacks are an item path and a count each. An empty slot
    /// has no item.
    /// </summary>
    private static Dictionary<string, decimal> StockOf(ActorObject actor, string inventory, Dictionary<string, ComponentObject> byPath, bool litres = false) =>
        ItemsIn(byPath.GetValueOrDefault($"{actor.ObjectReference.PathName}.{inventory}"), litres);

    /// <summary>
    /// What an inventory the actor points at holds (a machine's <c>mInputInventory</c>, a splitter's
    /// <c>mBufferInventory</c>); null when it has no such inventory.
    /// </summary>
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

    /// <summary>
    /// What's on each belt and lift, by its path. Since 1.0 the items are kept on conveyor chains: one ring of items per
    /// run of belts and lifts, listed from its head. Each conveyor says which stretch of the ring it has (first to last,
    /// wrapping round; -1 when it has none).
    /// </summary>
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

    /// <summary>
    /// The save leaves out values that equal the default, so a missing clock speed is 100%. The save stores a float
    /// (0.333333); the game works to 4 decimals of a percent (BR-B9), so round there before making it exact.
    /// </summary>
    /// <summary>
    /// BR-A16: the route of the drone this port is home to (<c>mStationDrone</c>). Its <c>FGDroneStationInfo</c> names
    /// the paired port's info (<c>mPairedStation</c>), and keeps the latest trips (<c>mLatestDroneTrips</c>).
    /// </summary>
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

    /// <summary>The last part of a path: <c>/Game/…/Recipe_IronPlate.Recipe_IronPlate_C</c> becomes <c>Recipe_IronPlate_C</c>.</summary>
    private static string ShortName(string path) => path[(path.LastIndexOf('.') + 1)..];

    private static string? ShortNameOrNull(string? path) => path is null ? null : ShortName(path);
}
