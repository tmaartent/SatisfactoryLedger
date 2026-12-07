namespace SatisfactoryLedger.World.Domain;

public sealed record FactoryConnection(BuildableId Inside, BuildableId? Outside, IReadOnlyList<ItemId> Items);
