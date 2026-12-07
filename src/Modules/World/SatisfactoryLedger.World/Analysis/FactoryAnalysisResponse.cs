namespace SatisfactoryLedger.World.Analysis;

internal sealed record FactoryAnalysisResponse(
    Guid FactoryId,
    string Name,
    bool Settled,
    AnalysisSummary Summary,
    GeneratorSummary GeneratorSummary,
    IReadOnlyList<FactoryOutput> Output,
    IReadOnlyList<FactoryInput> Input,
    FactoryPower? Power,
    IReadOnlyList<MachineFinding> Machines,
    IReadOnlyList<GeneratorFinding> Generators,
    IReadOnlyList<BottleneckFinding> Bottlenecks,
    IReadOnlyList<UnusedSupplyFinding> UnusedSupply,
    IReadOnlyList<UnknownSupplyFinding> UnknownSupply);