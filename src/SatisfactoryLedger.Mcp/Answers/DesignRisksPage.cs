namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRisksPage(string Family, string? Kind, int Total, RisksNotChecked? RisksNotChecked, IReadOnlyList<DesignRiskAnswer> Risks);
