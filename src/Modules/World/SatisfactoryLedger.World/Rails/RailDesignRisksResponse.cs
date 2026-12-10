namespace SatisfactoryLedger.World.Rails;

internal sealed record RailDesignRisksResponse(IReadOnlyList<RailDesignRiskResponse> Risks, IReadOnlyList<RailDesignRiskKindResponse> Kinds);
