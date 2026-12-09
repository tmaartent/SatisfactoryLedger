namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record DesignRiskReport(
    IReadOnlyList<DesignRisk> Risks,
    IReadOnlyDictionary<DesignRiskKind, KnownPipeFacts> Unchecked,
    IReadOnlyList<NeedlessPart> NeedlessParts,
    IReadOnlyDictionary<NeedlessPartKind, KnownPipeFacts> NeedlessUnchecked);
