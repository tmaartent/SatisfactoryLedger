using SatisfactoryLedger.World.SaveFile;

using Wire = SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Snapshots;

internal static class SavedDroneLayout
{
    private const int DecimalsOfAYaw = 2;

    public static HashSet<string> PortClassesOf(SavedDrones saved) => [.. saved.Ports.Select(port => port.ClassName)];

    public static HashSet<string> FuelsOf(SavedDrones saved) =>
    [
        .. saved.Ports.SelectMany(port => port.FuelInSlot),
        .. saved.Drones.Select(drone => drone.Fuel).OfType<string>(),
        .. saved.Drones.SelectMany(drone => drone.EnergyLeftMegajoules.Keys),
    ];

    public static Wire.DroneLayoutDocument From(SavedDrones saved) => new(
        [
            .. saved.Ports.Select(port => new Wire.DronePortDocument(
                port.Id.Id,
                port.ClassName,
                port.Name,
                SavedRailLayout.Centimetres(port.Place),
                Math.Round(port.Yaw, DecimalsOfAYaw),
                port.HasPowerLine,
                port.FuelInSlot,
                port.FuelBelt?.Id,
                port.CargoBelt?.Id,
                port.ToSend,
                port.Route is { } route ? new Wire.DroneRouteDocument(route.Paired.Id, route.DistanceMetres, route.LatestTripSeconds) : null)),
        ],
        [
            .. saved.Drones.Select(drone => new Wire.DroneDocument(
                drone.Id.Id,
                drone.Home.Id,
                drone.Fuel,
                drone.EnergyLeftMegajoules,
                drone.Queueing is { } queueing ? new Wire.QueueingDocument(queueing.Port.Id, queueing.Seconds) : null)),
        ]);
}
