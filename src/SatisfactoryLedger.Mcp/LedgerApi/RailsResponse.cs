namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record RailsResponse(IReadOnlyList<TrainResponse> Trains, IReadOnlyList<RiskKindResponse> TrainRiskKinds, string? TrainRisksNotCheckedBecause);
