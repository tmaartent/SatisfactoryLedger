namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record ConnectionFlow(BuildableId From, BuildableId To, IReadOnlyDictionary<ItemId, double> Items);
