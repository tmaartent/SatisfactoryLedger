using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailDesignRisk(
    RailDesignRiskKind Kind,
    RailRiskSite Site,
    BuildableId SitsAt,
    IReadOnlyList<BuildableId> Tracks,
    IReadOnlyList<DesignRiskNumber> Numbers,
    PointInMetres Place,
    bool Unused);
