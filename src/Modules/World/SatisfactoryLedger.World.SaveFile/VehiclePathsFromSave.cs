using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

using CurvePoint = SatisfactoryLedger.World.Domain.Rails.CurvePoint;
using PointInMetres = SatisfactoryLedger.World.Domain.Rails.PointInMetres;

using static SatisfactoryLedger.World.SaveFile.SavedProperties;

namespace SatisfactoryLedger.World.SaveFile;

internal static class VehiclePathsFromSave
{
    public static SavedVehiclePaths Of(Dictionary<string, ComponentObject> byPath)
    {
        List<VehiclePath> paths =
        [
            .. byPath.Values.OfType<ActorObject>()
                .Select(actor => (Actor: actor, Type: VehiclePathClasses.PathTypeOf(ShortName(actor.TypePath))))
                .Where(path => path.Type is not null && LinkedPath(path.Actor, "mStartNode") is not null && LinkedPath(path.Actor, "mEndNode") is not null)
                .Select(path => PathOf(path.Actor, path.Type!.Value))
                .OrderBy(path => path.Id.Id, StringComparer.Ordinal),
        ];
        Dictionary<string, BuildableId> nodeByGuid = byPath.Values
            .Where(saved => VehiclePathClasses.IsPathNode(ShortName(saved.TypePath)))
            .Select(node => (Guid: GuidOf(node, "mPathNodeGUID"), Node: BuildableId.Of(node.ObjectReference.PathName)))
            .Where(node => node.Guid is not null)
            .GroupBy(node => node.Guid!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Node, StringComparer.Ordinal);
        return new SavedVehiclePaths(paths, StationsOf(byPath), VehiclesOf(byPath, nodeByGuid));
    }

    private static List<TruckStation> StationsOf(Dictionary<string, ComponentObject> byPath)
    {
        Dictionary<string, string> nameOf = byPath.Values
            .Where(saved => VehiclePathClasses.IsStationIdentifier(ShortName(saved.TypePath)))
            .Select(identifier => (Station: LinkedPath(identifier, "mStation"), Name: NameOf(identifier, "mStationName")))
            .Where(identifier => identifier.Station is not null)
            .GroupBy(identifier => identifier.Station!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.Ordinal);
        return
        [
            .. byPath.Values.OfType<ActorObject>()
                .Select(actor => (Actor: actor, Fluid: VehiclePathClasses.IsFluidStation(ShortName(actor.TypePath))))
                .Where(station => station.Fluid is not null && LinkedPath(station.Actor, "mDockingPathNode") is not null)
                .Select(station => new TruckStation(
                    BuildableId.Of(station.Actor.ObjectReference.PathName),
                    nameOf.GetValueOrDefault(station.Actor.ObjectReference.PathName, ""),
                    BuildableId.Of(LinkedPath(station.Actor, "mDockingPathNode")!),
                    station.Actor.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsInLoadMode" && property.Value == 0),
                    station.Fluid!.Value,
                    PlaceOf(station.Actor))
                {
                    Records = RecordsOf(station.Actor),
                    ClassName = ShortName(station.Actor.TypePath),
                    Yaw = SaveFileReader.YawOf(station.Actor.Rotation),
                    Fuel = FuelAt(station.Actor.ObjectReference.PathName, station.Fluid!.Value, byPath),
                })
                .OrderBy(station => station.Id.Id, StringComparer.Ordinal),
        ];
    }

    private static StationFuel FuelAt(string station, bool fluid, Dictionary<string, ComponentObject> byPath) => new(
        [.. ItemsIn(byPath.GetValueOrDefault($"{station}.FuelInventory")).Keys.Order(StringComparer.Ordinal).Select(ItemId.Of)],
        byPath.GetValueOrDefault($"{station}.{GameClasses.FuelPortOf(fluid)}") is { } port && LinkedPath(port, "mConnectedComponent") is { } joined
            ? BuildableId.Of(joined[..joined.LastIndexOf('.')])
            : null);

    private static List<StationRecord> RecordsOf(ActorObject station) =>
    [
        .. StructsIn(station.Properties, "mVehicleTracking")
            .Select(record => (
                Vehicle: record.Values.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "OwnerVehicle")?.Value.PathName,
                Record: record))
            .Where(record => !string.IsNullOrEmpty(record.Vehicle))
            .Select(record => new StationRecord(
                BuildableId.Of(record.Vehicle!),
                FloatIn(record.Record, "AverageFuelConsumptionPerDock"),
                FloatIn(record.Record, "AverageTimeBetweenDocks"),
                record.Record.Values.OfType<BoolProperty>().Any(property => property.Name == "bHasEverBeenRefueled" && property.Value != 0))),
    ];

    private static decimal FloatIn(ArrayProperties values, string name) =>
        (decimal)(values.Values.OfType<FloatProperty>().FirstOrDefault(property => property.Name == name)?.Value ?? 0);

    private static VehiclePath PathOf(ActorObject actor, VehiclePathType type) => new(
        BuildableId.Of(actor.ObjectReference.PathName),
        type,
        BuildableId.Of(LinkedPath(actor, "mStartNode")!),
        BuildableId.Of(LinkedPath(actor, "mEndNode")!),
        VerdictsOf(actor),
        OverlapsOf(actor),
        actor.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsLegacyPath" && property.Value != 0),
        [
            .. (CurveOf(actor, "mSplinePoints") ?? []).Select(point => new CurvePoint(
                Metres(point.Location), Metres(point.ArriveTangent), Metres(point.LeaveTangent))),
        ],
        StructsIn(actor.Properties, "mPathBlocks").Count());

    private static List<PathVerdict> VerdictsOf(ActorObject path) =>
    [
        .. StructsIn(path.Properties, "mValidationData")
            .Select(verdict => (
                For: VehiclePathClasses.JudgedTypeOf(ShortName(verdict.Values.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "PathPreset")?.Value.PathName ?? "")),
                Info: verdict.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == "ValidationInfo")?.Value as ArrayProperties))
            .Where(verdict => verdict.For is not null && verdict.Info is not null)
            .Select(verdict => new PathVerdict(
                verdict.For!.Value,
                EnumIn(verdict.Info!.Values, "Result") ?? "Valid",
                (verdict.Info!.Values.OfType<FloatProperty>().FirstOrDefault(property => property.Name == "VirtualPathLength")?.Value ?? 0) / PointInMetres.CentimetresPerMetre)),
    ];

    private static string? EnumIn(IEnumerable<Property> properties, string name)
    {
        string? saved = properties.FirstOrDefault(property => property.Name == name) switch
        {
            EnumProperty value => value.Value,
            ByteProperty value => value.StringData,
            _ => null,
        };
        return string.IsNullOrEmpty(saved) ? null : saved[(saved.LastIndexOf(':') + 1)..];
    }

    private static List<BlockOverlap> OverlapsOf(ActorObject path) =>
    [
        .. StructsIn(path.Properties, "mPathBlocks").SelectMany((block, index) => StructsIn(block.Values, "OverlappingBlocks")
            .Select(overlap => (
                Segment: overlap.Values.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "Segment")?.Value.PathName,
                Index: overlap.Values.OfType<IntProperty>().FirstOrDefault(property => property.Name == "PathBlockIndex")?.Value ?? 0))
            .Where(overlap => !string.IsNullOrEmpty(overlap.Segment))
            .Select(overlap => new BlockOverlap(index, new PathBlock(BuildableId.Of(overlap.Segment!), overlap.Index)))),
    ];

    private static ItemId? FuelOf(ComponentObject vehicle, ComponentObject identifier, Dictionary<string, ComponentObject> byPath) =>
        ItemsIn(byPath.GetValueOrDefault($"{vehicle.ObjectReference.PathName}.FuelInventory")).Keys.FirstOrDefault() is { } inTank
            ? ItemId.Of(inTank)
            : LinkedPath(identifier, "mFuelTypeDescriptor") is { } chosen ? ItemId.Of(ShortName(chosen)) : null;

    private static List<Vehicle> VehiclesOf(Dictionary<string, ComponentObject> byPath, Dictionary<string, BuildableId> nodeByGuid) =>
    [
        .. byPath.Values
            .Where(saved => VehiclePathClasses.IsVehicleIdentifier(ShortName(saved.TypePath)))
            .Where(identifier => identifier.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsAutopilotEnabled" && property.Value != 0))
            .Select(identifier => (Identifier: identifier, Owner: byPath.GetValueOrDefault(LinkedPath(identifier, "mOwnerVehicle") ?? "")))
            .Select(vehicle => (vehicle.Identifier, vehicle.Owner, Type: vehicle.Owner is null ? null : VehiclePathClasses.VehicleTypeOf(ShortName(vehicle.Owner.TypePath))))
            .Where(vehicle => vehicle.Type is not null)
            .Select(vehicle => new Vehicle(
                BuildableId.Of(vehicle.Owner!.ObjectReference.PathName),
                vehicle.Type!.Value,
                NameOf(vehicle.Identifier, "mVehicleName"),
                [
                    .. (vehicle.Identifier.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mVehicleRoute")?.Property is ArrayStructProperty route
                            ? route.Values.OfType<SatisfactorySaveNet.Abstracts.Model.Typed.Guid>().Select(guid => guid.Value)
                            : [])
                        .Select(guid => nodeByGuid.GetValueOrDefault(guid) ?? BuildableId.Of(guid)),
                ])
            {
                Error = EnumIn(vehicle.Identifier.Properties, "mCurrentAutopilotErrorStatus"),
                Fuel = FuelOf(vehicle.Owner!, vehicle.Identifier, byPath),
                SavedPlace = vehicle.Owner is ActorObject actor ? new SavedPlace(PlaceOf(actor), SaveFileReader.YawOf(actor.Rotation)) : null,
            })
            .OrderBy(vehicle => vehicle.Name, StringComparer.Ordinal)
            .ThenBy(vehicle => vehicle.Id.Id, StringComparer.Ordinal),
    ];

    private static string NameOf(ComponentObject identifier, string property) =>
        identifier.Properties.FirstOrDefault(saved => saved.Name == property) switch
        {
            StrProperty name => name.Value,
            TextProperty { TableId: not null } => "",
            TextProperty name => name.Value ?? name.SourceText?.Value ?? name.TextKey ?? "",
            _ => "",
        };

    private static IEnumerable<ArrayProperties> StructsIn(IEnumerable<Property> properties, string name) =>
        properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == name)?.Property is ArrayStructProperty array
            ? array.Values.OfType<ArrayProperties>()
            : [];

    private static string? GuidOf(ComponentObject saved, string name) =>
        saved.Properties.OfType<StructProperty>().FirstOrDefault(property => property.Name == name)?.Value is SatisfactorySaveNet.Abstracts.Model.Typed.Guid guid
            ? guid.Value
            : null;

    private static PointInMetres PlaceOf(ActorObject actor) =>
        Metres(new SavedPosition(actor.Position.X, actor.Position.Y, actor.Position.Z));

    private static PointInMetres Metres(SavedPosition position) => PointInMetres.OfCentimetres(position.X, position.Y, position.Z);
}
