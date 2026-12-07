namespace SatisfactoryLedger.World.Domain.Tracing;

public sealed record TraceStep(IReadOnlyList<BuildableId> Machines, ItemId Item, double PerMinute);
