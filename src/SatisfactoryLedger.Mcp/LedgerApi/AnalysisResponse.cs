namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record AnalysisResponse(
    AnalysisSummary Summary,
    IReadOnlyList<MachineFinding> Machines,
    IReadOnlyList<BottleneckFinding> Bottlenecks,
    IReadOnlyList<UnusedSupplyFinding> UnusedSupply,
    IReadOnlyList<UnknownSupplyFinding> UnknownSupply);
