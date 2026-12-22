using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

using CurvePoint = SatisfactoryLedger.World.Domain.Rails.CurvePoint;
using PointInMetres = SatisfactoryLedger.World.Domain.Rails.PointInMetres;

namespace SatisfactoryLedger.World.SaveFile;

internal static class VehiclePathsFromSave
{
    private const double CentimetresPerMetre = 100;

    public static SavedVehiclePaths Of(Dictionary<string, ComponentObject> byPath)
    {
        List<VehiclePath> paths =
        [
            .. byPath.Values.OfType<ActorObject>()
                .Select(actor => (Actor: actor, Type: VehiclePathClasses.PathTypeOf(ShortName(actor.TypePath))))
                .Where(path => path.Type is not null && ObjectPath(path.Actor, "mStartNode") is not null && ObjectPath(path.Actor, "mEndNode") is not null)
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
            .Select(identifier => (Station: ObjectPath(identifier, "mStation"), Name: NameOf(identifier, "mStationName")))
            .Where(identifier => identifier.Station is not null)
            .GroupBy(identifier => identifier.Station!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.Ordinal);
        return
        [
            .. byPath.Values.OfType<ActorObject>()
                .Select(actor => (Actor: actor, Fluid: VehiclePathClasses.IsFluidStation(ShortName(actor.TypePath))))
                .Where(station => station.Fluid is not null && ObjectPath(station.Actor, "mDockingPathNode") is not null)
                .Select(station => new TruckStation(
                    BuildableId.Of(station.Actor.ObjectReference.PathName),
                    nameOf.GetValueOrDefault(station.Actor.ObjectReference.PathName, ""),
                    BuildableId.Of(ObjectPath(station.Actor, "mDockingPathNode")!),
                    station.Actor.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsInLoadMode" && property.Value == 0),
                    station.Fluid!.Value,
                    Metres(new SavedPosition(station.Actor.Position.X, station.Actor.Position.Y, station.Actor.Position.Z)))
                {
                    Records = RecordsOf(station.Actor),
                })
                .OrderBy(station => station.Id.Id, StringComparer.Ordinal),
        ];
    }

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
        BuildableId.Of(ObjectPath(actor, "mStartNode")!),
        BuildableId.Of(ObjectPath(actor, "mEndNode")!),
        VerdictsOf(actor),
        OverlapsOf(actor),
        actor.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsLegacyPath" && property.Value != 0),
        [
            .. (SaveFileReader.CurveOf(actor, "mSplinePoints") ?? []).Select(point => new CurvePoint(
                Metres(point.Location), Metres(point.ArriveTangent), Metres(point.LeaveTangent))),
        ]);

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
                (verdict.Info!.Values.OfType<FloatProperty>().FirstOrDefault(property => property.Name == "VirtualPathLength")?.Value ?? 0) / CentimetresPerMetre)),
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
        SaveFileReader.ItemsIn(byPath.GetValueOrDefault($"{vehicle.ObjectReference.PathName}.FuelInventory")).Keys.FirstOrDefault() is { } inTank
            ? ItemId.Of(inTank)
            : ObjectPath(identifier, "mFuelTypeDescriptor") is { } chosen ? ItemId.Of(ShortName(chosen)) : null;

    private static List<Vehicle> VehiclesOf(Dictionary<string, ComponentObject> byPath, Dictionary<string, BuildableId> nodeByGuid) =>
    [
        .. byPath.Values
            .Where(saved => VehiclePathClasses.IsVehicleIdentifier(ShortName(saved.TypePath)))
            .Where(identifier => identifier.Properties.OfType<BoolProperty>().Any(property => property.Name == "mIsAutopilotEnabled" && property.Value != 0))
            .Select(identifier => (Identifier: identifier, Owner: byPath.GetValueOrDefault(ObjectPath(identifier, "mOwnerVehicle") ?? "")))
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
                        .Where(nodeByGuid.ContainsKey)
                        .Select(guid => nodeByGuid[guid]),
                ])
            {
                Error = EnumIn(vehicle.Identifier.Properties, "mCurrentAutopilotErrorStatus"),
                Fuel = FuelOf(vehicle.Owner!, vehicle.Identifier, byPath),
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

    private static PointInMetres Metres(SavedPosition position) =>
        new(position.X / CentimetresPerMetre, position.Y / CentimetresPerMetre, position.Z / CentimetresPerMetre);

    private static string? ObjectPath(ComponentObject saved, string name) =>
        saved.Properties.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == name)?.Value.PathName is { Length: > 0 } path ? path : null;

    private static string ShortName(string path) => path[(path.LastIndexOf('.') + 1)..];
}
