using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DronePortAnswer(
    string Name,
    string? PairedWith,
    double? FlatDistanceMetres,
    int DronesBasedHere,
    IReadOnlyList<string> DronesFlyingInFrom,
    IReadOnlyList<QueueingDroneAnswer>? Queueing,
    bool Refuels,
    IReadOnlyList<DesignRiskAnswer> Risks)
{
    public static DronePortAnswer Of(PortRisksResponse port, DronesResponse drones, IReadOnlyList<DesignRiskAnswer> risks)
    {
        List<QueueingDroneAnswer> queueing =
        [
            .. drones.Drones
                .Where(drone => drone.Queueing?.Port.Id == port.Port.Id)
                .Select(drone => new QueueingDroneAnswer(Wording.DronePort(drone.Home.Name), drone.Queueing!.Seconds)),
        ];
        return new DronePortAnswer(
            Wording.DronePort(port.Port.Name),
            port.PairedWith is null ? null : Wording.DronePort(port.PairedWith.Name),
            port.FlatDistanceMetres,
            drones.BasedAt(port.Port).Count,
            [.. drones.FlyingInto(port.Port).Select(drone => Wording.DronePort(drone.Home.Name))],
            queueing.Count == 0 ? null : queueing,
            port.CanRefuel,
            risks);
    }
}
