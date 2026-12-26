using SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DroneResponse(
    string Id,
    DronePortResponse Home,
    DronePortResponse? PairedWith,
    double? FlatDistanceMetres,
    QueueingResponse? Queueing,
    IReadOnlyList<int> RiskIndexes)
{
    public static DroneResponse From(DroneResult drone) => new(
        drone.Id,
        DronePortResponse.From(drone.Home),
        drone.PairedWith is { } paired ? DronePortResponse.From(paired) : null,
        (double?)drone.FlatDistanceMetres,
        drone.Queueing is { } queueing ? new QueueingResponse(DronePortResponse.From(queueing.Port), (double)queueing.Seconds) : null,
        drone.RiskIndexes);
}
