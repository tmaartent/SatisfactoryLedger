namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TrainResponse(string Id, string Name, IReadOnlyList<TrainRiskResponse> Risks);
