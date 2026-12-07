namespace SatisfactoryLedger.World.Domain.Flow;

public sealed record UnusedSupply(BuildableId Provider, ItemId Item, double Offered, double Delivered);