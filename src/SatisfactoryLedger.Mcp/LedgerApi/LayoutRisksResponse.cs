namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record LayoutRisksResponse(IReadOnlyList<LayoutRiskResponse> Risks, IReadOnlyList<RiskKindResponse> Kinds, string? NotCheckedBecause);
