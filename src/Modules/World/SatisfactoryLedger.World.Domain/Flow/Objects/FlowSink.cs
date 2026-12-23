namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowSink(
    BuildableId Id, IReadOnlySet<ItemId>? Burns = null, bool LeftoversOnly = false, double? BurnRate = null, Inventory? Inventory = null) : FlowNode(Id)
{
    public BuildableId? FuelBelt { get; init; }
}