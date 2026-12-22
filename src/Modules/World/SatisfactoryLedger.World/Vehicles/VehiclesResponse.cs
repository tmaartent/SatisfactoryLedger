using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehiclesResponse(bool HoldsVehiclePaths, IReadOnlyList<VehicleResponse> Vehicles)
{
    public static VehiclesResponse From(VehiclePathsResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new VehiclesResponse(
            result.HoldsVehiclePaths,
            [
                .. result.Vehicles.Select(vehicle => new VehicleResponse(
                    vehicle.Id,
                    vehicle.Type,
                    vehicle.Name,
                    vehicle.Error,
                    vehicle.Fuel,
                    [.. vehicle.Stops.Select(stop => new VehicleStopResponse(stop.Node, stop.Station))],
                    [.. vehicle.Legs.Select(leg => new VehicleLegResponse(leg.Paths, leg.LengthMetres, leg.Problem))],
                    vehicle.RouteLengthMetres,
                    vehicle.RoundTripSeconds is { } seconds ? (double)seconds : null,
                    vehicle.RefuelsAt)),
            ]);
    }
}
