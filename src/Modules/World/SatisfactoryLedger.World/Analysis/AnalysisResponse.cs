namespace SatisfactoryLedger.World.Analysis;

internal sealed record AnalysisResponse(
    bool Settled,
    AnalysisSummary Summary,
    GeneratorSummary GeneratorSummary,
    IReadOnlyList<ApproximatePart> ApproximateParts,
    IReadOnlyList<MachineFinding> Machines,
    IReadOnlyList<BottleneckFinding> Bottlenecks,
    IReadOnlyList<UnusedSupplyFinding> UnusedSupply,
    IReadOnlyList<UnknownSupplyFinding> UnknownSupply,
    IReadOnlyList<GeneratorFinding> Generators,
    IReadOnlyList<DronePortFinding> DronePorts,
    IReadOnlyList<PipeFlowFinding> PipeFlows,
    IReadOnlyList<TruckStationFinding> TruckStations);