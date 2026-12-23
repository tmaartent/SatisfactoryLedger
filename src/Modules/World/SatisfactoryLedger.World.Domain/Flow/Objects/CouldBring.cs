namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record CouldBring(IReadOnlyDictionary<ItemId, double> PerMinute, CouldBringUnreliable? Unreliable);
