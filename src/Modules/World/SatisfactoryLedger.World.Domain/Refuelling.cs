using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain;

public static class Refuelling
{
    public static IReadOnlyDictionary<BuildableId, FuelBurn> OfDronePorts(
        IEnumerable<Drone> drones,
        IReadOnlyDictionary<BuildableId, ItemId> fuelInSlot,
        DroneTripCost cost,
        Func<ItemId, decimal?> energyOf)
    {
        ArgumentNullException.ThrowIfNull(drones);
        ArgumentNullException.ThrowIfNull(fuelInSlot);

        Dictionary<BuildableId, FuelBurn> burns = fuelInSlot.Keys.ToDictionary(port => port, FuelBurn (_) => new FuelBurn.NoOneRefuels.NoDroneRefuels());
        foreach (Drone drone in drones)
        {
            BuildableId? port = fuelInSlot.ContainsKey(drone.Home) ? drone.Home
                : fuelInSlot.ContainsKey(drone.Paired) ? drone.Paired
                : null;
            if (port is not { } refuelsAt)
            {
                continue;
            }

            Rate? burnt = drone.Route is { } route && energyOf(fuelInSlot[refuelsAt]) is { } energy
                ? route.FuelPerMinute(cost, energy)
                : null;
            burns[refuelsAt] = (burns[refuelsAt], burnt) switch
            {
                (FuelBurn.NoOneRefuels, { } rate) => new FuelBurn.Known(rate),
                (FuelBurn.Known sofar, { } rate) => new FuelBurn.Known(sofar.PerMinute + rate),
                _ => new FuelBurn.NotKnown(),
            };
        }

        return burns;
    }

    public static IReadOnlyDictionary<BuildableId, FuelBurn> OfTruckStations(IEnumerable<TruckStation> stations, IReadOnlyCollection<Vehicle> vehicles)
    {
        ArgumentNullException.ThrowIfNull(stations);
        ArgumentNullException.ThrowIfNull(vehicles);
        return stations.ToDictionary(station => station.Id, station => BurnAt(station, vehicles));
    }

    public static bool RefuelsAt(Vehicle vehicle, TruckStation station)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(station);
        return vehicle.StopsAt(station) && station.RecordOf(vehicle) is { EverRefuelled: true };
    }

    public static ItemId? OnlyFuelAt(TruckStation station, IEnumerable<Vehicle> vehicles)
    {
        ArgumentNullException.ThrowIfNull(vehicles);
        List<ItemId> fuels = [.. vehicles.Where(vehicle => RefuelsAt(vehicle, station)).Select(vehicle => vehicle.Fuel).OfType<ItemId>().Distinct()];
        return fuels.Count == 1 ? fuels[0] : null;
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
