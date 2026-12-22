using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal static class WorldMap
{
    public static WorldMapResponse For(SnapshotDocument snapshot, PipeResult? pipes)
    {
        Dictionary<string, ResourceNodeDocument> nodes = snapshot.ResourceNodes.ToDictionary(node => node.Name, StringComparer.Ordinal);
        List<BuildableDocument> placed = [.. snapshot.Buildables.Where(buildable => buildable.Position is not null)];
        IEnumerable<BuildableDocument> Having(BuildableDocumentRole role) => placed.Where(buildable => buildable.Role == role);
        VehiclePathShapes vehiclePaths = VehiclePathShapes.Of(snapshot.VehiclePaths);
        Dictionary<string, MapHeadLift> headLifts = (pipes?.HeadLifts ?? [])
            .ToDictionary(lift => lift.Pipe, lift => new MapHeadLift(lift.Status, lift.Metres), StringComparer.Ordinal);

        return new WorldMapResponse(
            [
                .. Having(BuildableDocumentRole.Machine)
                    .Select(machine => new MapMachine(
                        machine.Id, machine.ClassName, machine.Recipe, machine.Position!, machine.Yaw ?? 0, machine.InputContents, machine.OutputContents))
            ],
            [
                .. Having(BuildableDocumentRole.Provider)
                    .Select(provider =>
                    {
                        ResourceNodeDocument? node = provider.Node is not null && nodes.TryGetValue(provider.Node, out ResourceNodeDocument? found) ? found : null;
                        return new MapProvider(
                            provider.Id, provider.ClassName, provider.Resource ?? node?.Resource, provider.Node, node?.Purity, provider.Position!, provider.Yaw ?? 0);
                    })
            ],
            [
                .. snapshot.Buildables.Where(buildable => buildable.Curve is { Count: > 0 })
                    .Select(conveyor => new MapConveyor(
                        conveyor.Id,
                        conveyor.ClassName,
                        conveyor.Kind == LogisticsKind.Pipe ? MapConveyorKind.Pipe : MapConveyorKind.Belt,
                        conveyor.Curve!,
                        conveyor.Contents,
                        conveyor.LooseEnds ?? 0,
                        headLifts.GetValueOrDefault(conveyor.Id)))
            ],
            [.. Having(BuildableDocumentRole.Logistics).Where(logistics => logistics.Curve is not { Count: > 0 }).Select(buildable => Building(buildable))],
            [.. Having(BuildableDocumentRole.Consumer).Select(buildable => Building(buildable))],
            snapshot.Footprints ?? [],
            MapRails.From(RailShapes.Of(snapshot.Rails)),
            VehiclePathShapesToMap.PathsOf(vehiclePaths),
            VehiclePathShapesToMap.TruckStationsOf(vehiclePaths, snapshot));
    }

    private static MapBuilding Building(BuildableDocument buildable) =>
        new(buildable.Id, buildable.ClassName, buildable.Position!, buildable.Yaw ?? 0, buildable.Contents,
            buildable.IsGenerator);
}