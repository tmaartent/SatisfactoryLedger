namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRisksSummary(string SnapshotId, int Total, IReadOnlyList<DesignRiskFamilySummary> Families);
