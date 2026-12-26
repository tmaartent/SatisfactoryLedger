namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record VehiclesResponse(
    IReadOnlyList<VehicleResponse> Vehicles,
    IReadOnlyList<RiskKindResponse> VehicleRiskKinds,
    string? VehicleRisksNotCheckedBecause);
