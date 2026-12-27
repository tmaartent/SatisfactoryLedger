namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record RailsResponse(
    IReadOnlyList<TrainResponse> Trains,
    IReadOnlyList<TrainRiskResponse> TrainRisks,
    IReadOnlyList<RiskKindResponse> TrainRiskKinds,
    string? TrainRisksNotCheckedBecause);
