using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;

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

    public static IReadOnlyList<MapTruckStation> TruckStationsOf(VehiclePathShapes shapes) =>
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
            station.Cargo,
            station.FuelInSlot,
            station.Holds,
            station.Vehicles)),
    ];
}
