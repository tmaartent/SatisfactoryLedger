namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRisksResponse(IReadOnlyList<DesignRiskResponse> Risks, IReadOnlyList<DesignRiskKindResponse> Kinds);
