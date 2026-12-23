using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailDesignRisksResponse(
    IReadOnlyList<RailDesignRiskResponse> Risks,
    IReadOnlyList<RiskKindResponse<RailDesignRiskKind, RailDesignRiskOrder>> Kinds,
    string? NotCheckedBecause);
