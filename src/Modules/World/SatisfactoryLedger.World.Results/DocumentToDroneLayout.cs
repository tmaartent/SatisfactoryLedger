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
                HasCargoToSend = port.HasCargoToSend is true,
                Route = port.Route is { } route ? new DroneRoute(BuildableId.Of(route.Paired), route.DistanceMetres, route.LatestTripSeconds) : null,
            }),
        ],
        [
            .. drones.Drones.Select(drone => new Drone(BuildableId.Of(drone.Id), BuildableId.Of(drone.Home))
            {
                Queueing = drone.Queueing is { } queueing ? new Queueing(BuildableId.Of(queueing.Port), queueing.Seconds) : null,
            }),
        ]);
}
