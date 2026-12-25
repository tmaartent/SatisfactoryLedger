using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Drones;

using Wire = SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Results;

public static class DroneResults
{
    extension(Wire.DronesResult)
    {
        public static Wire.DronesResult Compute(Wire.DronesDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);
            DroneLayout layout = document.Layout is { } held ? DocumentToDroneLayout.LayoutOf(held) : new DroneLayout([], []);
            return new Wire.DronesResult(
                Wire.DronesResult.CurrentVersion,
                document.Layout is not null,
                [.. layout.Drones.Select(drone => ResultOf(layout, drone))],
                [.. layout.Ports.Select(ResultOf)]);
        }
    }

    private static Wire.DroneResult ResultOf(DroneLayout layout, Drone drone) => new(
        drone.Id.Id,
        PortOf(layout, drone.Home),
        layout.FlightOf(drone) is { } flight ? PortOf(layout, flight.Paired) : null,
        drone.Queueing is { } queueing ? new Wire.QueueingResult(PortOf(layout, queueing.Port), queueing.Seconds) : null);

    private static Wire.DronePortResult PortOf(DroneLayout layout, BuildableId port) => ResultOf(layout.PortOf(port));

    private static Wire.DronePortResult ResultOf(DronePort port) => new(port.Id.Id, port.Name, RailShapes.Answered(port.Place));
}
