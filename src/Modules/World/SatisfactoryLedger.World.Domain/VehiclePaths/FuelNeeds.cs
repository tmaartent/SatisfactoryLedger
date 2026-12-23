using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Flow;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class FuelNeeds
{
    private const int MegajoulesPerMetre = 5;

    public static IReadOnlyList<FuelNeed> Of(VehiclePathLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        Vehicle[] driving =
        [
            .. layout.Vehicles
                .Where(vehicle => vehicle.Type != VehicleType.FactoryCart && vehicle.Stops.Count > 1)
                .OrderBy(vehicle => vehicle.Id.Id, StringComparer.Ordinal),
        ];
        return
        [
            .. layout.Stations
                .Where(station => station.CanRefuel != false)
                .OrderBy(station => station.Id.Id, StringComparer.Ordinal)
                .Select(station => (Station: station, Vehicles: driving.Where(vehicle => vehicle.StopsAt(station)).ToList()))
                .Where(refuelling => refuelling.Vehicles.Count > 0)
                .Select(refuelling => NeedAt(layout, refuelling.Station, refuelling.Vehicles)),
        ];
    }

    public static bool CantKeepUp(Rate needed, double couldBring)
    {
        ArgumentNullException.ThrowIfNull(needed);
        return needed.ToDouble() - couldBring > SteadyState.Tolerance;
    }

    private static FuelNeed NeedAt(VehiclePathLayout layout, TruckStation station, List<Vehicle> vehicles) =>
        vehicles.Select(vehicle => WhyUnknown(layout, vehicle)).FirstOrDefault(why => why is not null) is { } unknown ? new FuelNeed(station, null, []) { Unknown = unknown }
        : FuelAt(station, vehicles) is not { } fuel ? new FuelNeed(station, null, []) { Unknown = FuelNeedUnknown.DifferentFuels }
        : new FuelNeed(station, fuel, [.. vehicles.Select(vehicle => new FuelShare(vehicle.Id, ShareAt(layout, station, vehicle)))]);

    private static FuelNeedUnknown? WhyUnknown(VehiclePathLayout layout, Vehicle vehicle) =>
        vehicle.Stops.Any(stop => layout.StationAt(stop) is { CanRefuel: null }) ? FuelNeedUnknown.NoStationFuel
        : layout.RouteOf(vehicle).LengthMetres is null ? FuelNeedUnknown.NoPredictedRoute
        : layout.RoundTripSecondsOf(vehicle) is null ? FuelNeedUnknown.NoTwoDocks
        : vehicle.Fuel is null || !layout.FuelMegajoules.ContainsKey(vehicle.Fuel) ? FuelNeedUnknown.NoFuelEnergy
        : null;

    private static ItemId? FuelAt(TruckStation station, List<Vehicle> vehicles) =>
        vehicles.Select(vehicle => vehicle.Fuel).Concat(station.Fuel?.InSlot ?? []).Distinct().ToList() is [{ } only] ? only : null;

    private static Rate ShareAt(VehiclePathLayout layout, TruckStation station, Vehicle vehicle)
    {
        decimal metres = (decimal)layout.RouteOf(vehicle).LengthMetres!.Value;
        int dockingHere = vehicle.Stops.Count(stop => stop == station.DockingNode);
        int refuelStops = vehicle.Stops.Count(stop => layout.StationAt(stop)?.CanRefuel == true);
        return metres == 0
            ? Rate.Zero
            : Rate.FromRecipe(
                metres * MegajoulesPerMetre * dockingHere,
                layout.RoundTripSecondsOf(vehicle)!.Value * layout.FuelMegajoules[vehicle.Fuel!] * refuelStops);
    }
}
