using SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DroneResponse(string Id, DronePortReferenceResponse Home, DronePortReferenceResponse? PairedWith, QueueingResponse? Queueing, IReadOnlyList<int> RiskIndexes)
{
    public static DroneResponse From(DroneResult drone) => new(
        drone.Id,
        DronePortReferenceResponse.From(drone.Home),
        drone.PairedWith is { } paired ? DronePortReferenceResponse.From(paired) : null,
        drone.Queueing is { } queueing ? new QueueingResponse(DronePortReferenceResponse.From(queueing.Port), (double)queueing.Seconds) : null,
        drone.RiskIndexes);
}
