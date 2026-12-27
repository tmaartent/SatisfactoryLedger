namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record PipeRisksResponse(IReadOnlyList<PipeRiskResponse> Risks, IReadOnlyList<RiskKindResponse> Kinds);
