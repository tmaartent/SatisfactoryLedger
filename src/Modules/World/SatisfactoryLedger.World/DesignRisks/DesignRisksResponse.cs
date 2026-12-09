namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRisksResponse(
    IReadOnlyList<DesignRiskResponse> Risks,
    IReadOnlyList<DesignRiskKindResponse> Kinds,
    IReadOnlyList<NeedlessPartResponse> NeedlessParts,
    IReadOnlyList<NeedlessPartKindResponse> NeedlessKinds);
