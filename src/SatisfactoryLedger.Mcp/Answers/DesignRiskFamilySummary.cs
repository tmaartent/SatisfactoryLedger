namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRiskFamilySummary(
    string Family,
    string Status,
    string? Reason = null,
    int? Total = null,
    int? UnusedLeftOut = null,
    string? NotCheckedBecause = null,
    IReadOnlyList<DesignRiskKindAnswer>? Kinds = null);
