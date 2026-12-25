using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Drones;

using Wire = SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Results;

internal static class DocumentToDroneLayout
{
    public static DroneLayout LayoutOf(Wire.DroneLayoutDocument drones) => new(
        [
            .. drones.Ports.Select(port => new DronePort(BuildableId.Of(port.Id), port.Name, DocumentToLayout.Metres(port.Place))
            {
                HasPowerLine = port.HasPowerLine,
                CanRefuel = port.CanRefuel is true,
                FuelInSlot = port.FuelInSlot is [var fuel, ..] ? ItemId.Of(fuel) : null,
                HasCargoToSend = port.HasCargoToSend is true,
                Route = port.Route is { } route ? new DroneRoute(BuildableId.Of(route.Paired), route.DistanceMetres, route.LatestTripSeconds) : null,
            }),
        ],
        [
            .. drones.Drones.Select(drone => new Drone(BuildableId.Of(drone.Id), BuildableId.Of(drone.Home))
            {
                Fuel = drone.Fuel is { } fuel ? ItemId.Of(fuel) : null,
                EnergyLeftMegajoules = ByItem(drone.EnergyLeftMegajoules),
                Queueing = drone.Queueing is { } queueing ? new Queueing(BuildableId.Of(queueing.Port), queueing.Seconds) : null,
            }),
        ])
    {
        FuelMetresPerSecond = ByItem(drones.FuelMetresPerSecond ?? new Dictionary<string, decimal>()),
    };

    private static Dictionary<ItemId, decimal> ByItem(IReadOnlyDictionary<string, decimal> amounts) =>
        amounts.ToDictionary(amount => ItemId.Of(amount.Key), amount => amount.Value);
}
