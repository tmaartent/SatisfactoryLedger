using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainRisk(
    TrainRiskKind Kind,
    IReadOnlyList<BuildableId> Trains,
    TrainStation? From,
    TrainStation? To,
    TrainRiskSite Site,
    BuildableId SitsAt,
    IReadOnlyList<BuildableId> Tracks,
    IReadOnlyList<DesignRiskNumber> Numbers,
    PointInMetres? Place)
{
    public IReadOnlyList<BuildableId> HeldUp { get; init; } = [];
}
