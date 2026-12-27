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
    public static DronePortAnswer Of(PortRisksResponse port, DronesResponse drones, IReadOnlyList<DesignRiskAnswer> risks) => new(
        Wording.DronePort(port.Port.Name),
        port.PairedWith is null ? null : Wording.DronePort(port.PairedWith.Name),
        port.FlatDistanceMetres,
        port.BasedIndexes.Count,
        [.. port.FlyingInIndexes.Select(index => HomeOf(drones.Drones[index]))],
        port.QueueingIndexes.Count == 0
            ? null
            : [.. port.QueueingIndexes.Select(index => drones.Drones[index]).Select(drone => new QueueingDroneAnswer(HomeOf(drone), drone.Queueing!.Seconds))],
        port.CanRefuel,
        risks);

    private static string HomeOf(DroneResponse drone) => Wording.DronePort(drone.Home.Name);
}
