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
    PointInMetres? Place) : IRailRisk<TrainRiskKind>
{
    public IReadOnlyList<BuildableId> HeldUp { get; init; } = [];

    public TrainStanding? Standing { get; init; }
}
