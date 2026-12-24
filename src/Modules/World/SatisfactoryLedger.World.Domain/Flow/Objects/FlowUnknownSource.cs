namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowUnknownSource(
    BuildableId Id,
    IReadOnlyDictionary<ItemId, double> Stock,
    Carries Carries = Carries.Anything,
    IReadOnlySet<ItemId>? Burns = null,
    double? BurnRate = null,
    Inventory? Inventory = null,
    IReadOnlySet<ItemId>? Cargo = null) : FlowNode(Id)
{
    public BuildableId? FuelBelt { get; init; }

    internal HashSet<ItemId> Supplies(IReadOnlyCollection<ItemId> wanted)
    {
        if (Cargo is { } cargo)
        {
            return [.. wanted.Where(cargo.Contains)];
        }

        HashSet<ItemId> held = Holds();
        return held.Overlaps(wanted) ? [.. wanted.Where(held.Contains)] : [.. wanted];
    }

    internal HashSet<ItemId> Holds() => [.. Stock.Where(stock => stock.Value > 0).Select(stock => stock.Key)];
}