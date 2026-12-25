using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Drones;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Drones;

internal static class DroneFuelBurns
{
    private static readonly PointInMetres PlaceDoesntMatter = new(0, 0, 0);

    public static IReadOnlyDictionary<BuildableId, FuelBurn> Of(SnapshotDocument snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.DronePorts is not [var copied, ..])
        {
            return new Dictionary<BuildableId, FuelBurn>();
        }

        return PortsInTheFlow(snapshot).FuelBurns(
            new DroneTripCost(copied.TripEnergyMegajoules, copied.TripEnergyPerMetreMegajoules),
            fuel => copied.Fuels.TryGetValue(fuel.Id, out decimal energy) ? energy : null);
    }

    private static DroneLayout PortsInTheFlow(SnapshotDocument snapshot)
    {
        HashSet<string> portClasses = [.. snapshot.DronePorts!.Select(port => port.Id)];
        Dictionary<string, DroneRouteDocument?>? routes = snapshot.Drones?.Ports.ToDictionary(port => port.Id, port => port.Route, StringComparer.Ordinal);
        List<DronePort> ports =
        [
            .. snapshot.Buildables
                .Where(buildable => portClasses.Contains(buildable.ClassName))
                .Select(buildable => new DronePort(BuildableId.Of(buildable.Id), "", PlaceDoesntMatter)
                {
                    FuelInSlot = buildable.Burns is [var fuel, ..] ? ItemId.Of(fuel) : null,
                    Route = RouteOf(routes is null ? buildable.Drone : routes.GetValueOrDefault(buildable.Id)),
                }),
        ];
        return new DroneLayout(ports, snapshot.Drones is { } read ? DronesAt(ports, read) : OneAtEachPairedPort(ports));
    }

    private static List<Drone> DronesAt(List<DronePort> ports, DroneLayoutDocument read)
    {
        HashSet<BuildableId> inTheFlow = [.. ports.Select(port => port.Id)];
        return
        [
            .. read.Drones
                .Select(drone => new Drone(BuildableId.Of(drone.Id), BuildableId.Of(drone.Home)))
                .Where(drone => inTheFlow.Contains(drone.Home)),
        ];
    }

    private static List<Drone> OneAtEachPairedPort(List<DronePort> ports) =>
        [.. ports.Where(port => port.Route is not null).Select(port => new Drone(port.Id, port.Id))];

    private static DroneRoute? RouteOf(DroneRouteDocument? route) =>
        route is null ? null : new DroneRoute(BuildableId.Of(route.Paired), route.DistanceMetres, route.LatestTripSeconds);
}
