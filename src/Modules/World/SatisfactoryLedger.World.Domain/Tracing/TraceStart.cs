namespace SatisfactoryLedger.World.Domain.Tracing;

public sealed record TraceStart(TraceCause Cause, ItemId Item, IReadOnlyList<BuildableId> At, IReadOnlyList<TraceStep> Path, double PerMinute)
{
    public IReadOnlyDictionary<BuildableId, double> Others { get; init; } = new Dictionary<BuildableId, double>();

    public IReadOnlyDictionary<ItemId, double> ShortOf { get; init; } = new Dictionary<ItemId, double>();

    public MoreCapacity? MoreCapacity { get; init; }
}
