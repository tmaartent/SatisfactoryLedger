namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record FactoryAnalysisResponse(
    string FactoryId,
    string Name,
    AnalysisSummary Summary,
    IReadOnlyList<FactoryFlow> Input,
    IReadOnlyList<FactoryFlow> Output,
    FactoryPower? Power,
    IReadOnlyList<MachineFinding> Machines);
