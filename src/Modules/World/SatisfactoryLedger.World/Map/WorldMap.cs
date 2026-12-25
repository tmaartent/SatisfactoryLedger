using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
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
        List<TruckStationDocument> unconnected = UnconnectedTruckStations(snapshot);
        VehiclePathShapes vehiclePaths = VehiclePathShapes.Of(snapshot.VehiclePaths, TruckStationsInTheFlow.Of(snapshot));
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
                    }),
                .. unconnected.Where(station => station.Unloads)
                    .Select(station => new MapProvider(station.Id, station.ClassName!, null, null, null, PlaceOf(station.Place), station.Yaw ?? 0)),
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
            [
                .. Having(BuildableDocumentRole.Consumer).Select(buildable => Building(buildable)),
                .. unconnected.Where(station => !station.Unloads)
                    .Select(station => new MapBuilding(station.Id, station.ClassName!, PlaceOf(station.Place), station.Yaw ?? 0, null, false)),
                .. DronePortsWithoutBelts(snapshot)
                    .Select(port => new MapBuilding(port.Id, port.ClassName, PlaceOf(port.Place), port.Yaw, null, false)),
            ],
            snapshot.Footprints ?? [],
            MapRails.From(RailShapes.Of(snapshot.Rails)),
            VehiclePathShapesToMap.PathsOf(vehiclePaths),
            VehiclePathShapesToMap.TruckStationsOf(vehiclePaths),
            VehiclePathShapesToMap.VehiclesOf(vehiclePaths),
            vehiclePaths.HoldsSavedPlaces);
    }

    private static List<TruckStationDocument> UnconnectedTruckStations(SnapshotDocument snapshot)
    {
        HashSet<string> inTheFlow = [.. snapshot.Buildables.Select(buildable => buildable.Id)];
        return [.. (snapshot.VehiclePaths?.Stations ?? []).Where(station => station.ClassName is not null && !inTheFlow.Contains(station.Id))];
    }

    private static IEnumerable<Contracts.Drones.DronePortDocument> DronePortsWithoutBelts(SnapshotDocument snapshot)
    {
        HashSet<string> inTheFlow = [.. snapshot.Buildables.Select(buildable => buildable.Id)];
        return (snapshot.Drones?.Ports ?? []).Where(port => !inTheFlow.Contains(port.Id));
    }

    private static PositionDocument PlaceOf(Contracts.Rails.PositionDocument place) => new(place.X, place.Y, place.Z);

    private static MapBuilding Building(BuildableDocument buildable) =>
        new(buildable.Id, buildable.ClassName, buildable.Position!, buildable.Yaw ?? 0, buildable.Contents,
            buildable.IsGenerator);
}