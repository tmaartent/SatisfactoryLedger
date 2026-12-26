namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DronesResponse(
    IReadOnlyList<DroneResponse> Drones,
    IReadOnlyList<PortRisksResponse> Ports,
    IReadOnlyList<DroneRiskResponse> Risks,
    IReadOnlyList<RiskKindResponse> RiskKinds,
    string? RisksNotCheckedBecause)
{
    public IReadOnlyList<DroneResponse> BasedAt(DronePortResponse port) => [.. Drones.Where(drone => drone.Home.Id == port.Id)];

    public IReadOnlyList<DroneResponse> FlyingInto(DronePortResponse port) => [.. Drones.Where(drone => drone.PairedWith?.Id == port.Id)];
}
