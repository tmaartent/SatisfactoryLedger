using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal static class VehiclePathShapesToMap
{
    public static IReadOnlyList<MapVehiclePath> PathsOf(VehiclePathShapes shapes) =>
    [
        .. shapes.Paths.Select(path => new MapVehiclePath(
            path.Id,
            path.Type,
            path.VehiclePathNetwork,
            path.Unused,
            path.Legacy,
            path.Condition,
            [.. path.Verdicts.Select(verdict => new PathVerdictResponse(verdict.For, verdict.Verdict, verdict.VirtualLengthMetres))],
            [
                .. path.Curve.Select(point => new TrackCurvePoint(
                    RailsResultToResponse.PositionOf(point.Location),
                    RailsResultToResponse.PositionOf(point.ArriveTangent),
                    RailsResultToResponse.PositionOf(point.LeaveTangent))),
            ])),
    ];

    public static IReadOnlyList<MapVehicle> VehiclesOf(VehiclePathShapes shapes) =>
        [.. shapes.Vehicles.Select(vehicle => new MapVehicle(vehicle.Id, vehicle.Type, RailsResultToResponse.PositionOf(vehicle.Place), vehicle.Yaw))];

    public static IReadOnlyList<MapTruckStation> TruckStationsOf(VehiclePathShapes shapes, SnapshotDocument snapshot)
    {
        if (snapshot.VehiclePaths is not { } vehiclePaths)
        {
            return [];
        }

        VehiclePathLayout layout = DocumentToVehiclePathLayout.LayoutOf(vehiclePaths);
        var cargo = new StationCargo(layout, snapshot.ToWorldGraph());
        Dictionary<string, TruckStation> stationOf = layout.Stations.ToDictionary(station => station.Id.Id, StringComparer.Ordinal);
        HashSet<string> stations = [.. shapes.TruckStations.Select(station => station.Id)];
        Dictionary<string, BuildableDocument> inTheFlow = snapshot.Buildables
            .Where(buildable => stations.Contains(buildable.Id))
            .ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        return
        [
            .. shapes.TruckStations.Select(station => new MapTruckStation(
                station.Id,
                station.Name,
                RailsResultToResponse.PositionOf(station.Place),
                station.Unloads,
                station.Fluid,
                station.VehiclePathNetwork,
                station.Unused,
                station.Refuelling,
                station.FuelPerMinute,
                station.Fuel,
                [.. cargo.Of(stationOf[station.Id]).Select(item => item.Id).Order(StringComparer.Ordinal)],
                inTheFlow.GetValueOrDefault(station.Id)?.Burns,
                inTheFlow.GetValueOrDefault(station.Id)?.Stock,
                station.Vehicles)),
        ];
    }
}
