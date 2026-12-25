using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Drones;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain;

public static class Refuelling
{
    public static BuildableId? RefuelsAt(DroneFlight flight, Func<BuildableId, bool> hasFuel)
    {
        ArgumentNullException.ThrowIfNull(flight);
        ArgumentNullException.ThrowIfNull(hasFuel);
        return hasFuel(flight.Home) ? flight.Home
            : hasFuel(flight.Paired) ? flight.Paired
            : null;
    }

    public static IReadOnlyDictionary<BuildableId, TruckStationRefuelling> OfTruckStations(IEnumerable<TruckStation> stations, IReadOnlyCollection<Vehicle> vehicles)
    {
        ArgumentNullException.ThrowIfNull(stations);
        ArgumentNullException.ThrowIfNull(vehicles);
        return stations.ToDictionary(station => station.Id, station => RefuellingAt(station, vehicles));
    }

    public static bool RefuelsAt(Vehicle vehicle, TruckStation station)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(station);
        return vehicle.StopsAt(station) && station.RecordOf(vehicle) is { EverRefuelled: true };
    }

    private static TruckStationRefuelling RefuellingAt(TruckStation station, IReadOnlyCollection<Vehicle> vehicles)
    {
        FuelBurn burn = BurnAt(station, vehicles);
        if (burn is not FuelBurn.Known)
        {
            return new TruckStationRefuelling(burn, OnlyKnownFuel: null, EveryFuelKnown: false);
        }

        List<ItemId?> fuels = [.. vehicles.Where(vehicle => RefuelsAt(vehicle, station)).Select(vehicle => vehicle.Fuel)];
        List<ItemId> known = [.. fuels.OfType<ItemId>().Distinct()];
        return new TruckStationRefuelling(burn, known.Count == 1 ? known[0] : null, fuels.All(fuel => fuel is not null));
    }

    private static FuelBurn BurnAt(TruckStation station, IReadOnlyCollection<Vehicle> vehicles)
    {
        List<StationRecord?> counted =
        [
            .. vehicles
                .Where(vehicle => vehicle.StopsAt(station))
                .Select(station.RecordOf),
        ];
        if (counted.Any(record => record is null || (record.EverRefuelled && record.SecondsBetweenDocks <= 0)))
        {
            return new FuelBurn.NotKnown();
        }

        List<StationRecord> refuelling = [.. counted.OfType<StationRecord>().Where(record => record.EverRefuelled)];
        return refuelling.Count == 0
            ? new FuelBurn.NoOneRefuels.NoVehicleRefuels()
            : new FuelBurn.Known(refuelling.Select(record => record.FuelPerDock > 0 ? Rate.FromRecipe(record.FuelPerDock, record.SecondsBetweenDocks) : Rate.Zero).Aggregate((sum, rate) => sum + rate));
    }
}
