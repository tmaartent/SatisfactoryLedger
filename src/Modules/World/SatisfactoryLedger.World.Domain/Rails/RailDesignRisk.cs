using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailDesignRisk(
    RailDesignRiskKind Kind,
    RailRiskSite Site,
    BuildableId SitsAt,
    IReadOnlyList<BuildableId> Tracks,
    IReadOnlyList<BuildableId> SignalsInError,
    IReadOnlyList<DesignRiskNumber> Numbers,
    PointInMetres? Place,
    bool Unused)
{
    public IReadOnlyList<string> Trains { get; init; } = [];
}
