using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public static class DroneRefuelling
{
    public static IReadOnlyDictionary<BuildableId, FuelBurn> FuelBurns(
        IEnumerable<Drone> drones,
        IReadOnlyDictionary<BuildableId, ItemId> fuelInSlot,
        DroneTripCost cost,
        Func<ItemId, decimal?> energyOf)
    {
        ArgumentNullException.ThrowIfNull(drones);
        ArgumentNullException.ThrowIfNull(fuelInSlot);

        Dictionary<BuildableId, FuelBurn> burns = fuelInSlot.Keys.ToDictionary(port => port, FuelBurn (_) => new FuelBurn.NoDroneRefuels());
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
                (FuelBurn.NoDroneRefuels, { } rate) => new FuelBurn.Known(rate),
                (FuelBurn.Known sofar, { } rate) => new FuelBurn.Known(sofar.PerMinute + rate),
                _ => new FuelBurn.NotKnown(),
            };
        }

        return burns;
    }
}
