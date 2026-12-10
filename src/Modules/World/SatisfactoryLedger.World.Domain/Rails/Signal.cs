namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Signal(BuildableId Id, SignalKind Kind, IReadOnlyList<TrackEnd> Guarded, IReadOnlyList<TrackEnd> Observed, bool IsTwoWay)
{
    public PointInMetres? StandsAt { get; init; }
}
