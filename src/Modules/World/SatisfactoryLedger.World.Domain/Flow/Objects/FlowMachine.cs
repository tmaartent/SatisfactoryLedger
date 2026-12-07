namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowMachine(
    BuildableId Id,
    IReadOnlyDictionary<ItemId, double> Demand,
    IReadOnlyDictionary<ItemId, double> Production,
    IReadOnlySet<ItemId>? Stocked = null,
    IReadOnlySet<ItemId>? Leaving = null) : FlowNode(Id);