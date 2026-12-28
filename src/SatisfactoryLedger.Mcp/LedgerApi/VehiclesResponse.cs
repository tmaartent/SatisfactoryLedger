namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record VehiclesResponse(
    IReadOnlyList<VehicleResponse> Vehicles,
    IReadOnlyList<VehicleRiskResponse> VehicleRisks,
    IReadOnlyList<RiskKindResponse> VehicleRiskKinds,
    string? VehicleRisksNotCheckedBecause);
