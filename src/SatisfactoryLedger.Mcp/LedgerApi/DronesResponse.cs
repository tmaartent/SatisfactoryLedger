namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DronesResponse(
    IReadOnlyList<DroneResponse> Drones,
    IReadOnlyList<DroneRiskResponse> Risks,
    IReadOnlyList<RiskKindResponse> RiskKinds,
    string? RisksNotCheckedBecause);
