namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRisksPage(string Family, string? Kind, int Total, IReadOnlyList<DesignRiskAnswer> Risks);
