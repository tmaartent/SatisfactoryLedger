using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailDesignRisksResponse(
    IReadOnlyList<RailDesignRiskResponse> Risks,
    IReadOnlyList<RailRiskKindResponse<RailDesignRiskKind, RailDesignRiskOrder>> Kinds,
    string? NotCheckedBecause);
