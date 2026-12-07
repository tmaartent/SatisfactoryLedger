namespace SatisfactoryLedger.World.Domain;

public sealed record Inventory(InventoryKind Kind, decimal Size, IReadOnlyDictionary<ItemId, decimal> Holds, IReadOnlyDictionary<ItemId, int> StackSizes)
{
    public IReadOnlyDictionary<ItemId, double> Arriving { get; init; } = new Dictionary<ItemId, double>();

    public static Inventory OfSlots(int slots, IReadOnlyDictionary<ItemId, decimal> holds, IReadOnlyDictionary<ItemId, int> stackSizes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(slots);
        return new Inventory(InventoryKind.Slots, slots, holds, stackSizes);
    }

    public static Inventory OfFluid(decimal cubicMetres, IReadOnlyDictionary<ItemId, decimal> holds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cubicMetres);
        return new Inventory(InventoryKind.Fluid, cubicMetres, holds, new Dictionary<ItemId, int>());
    }

    public static Inventory OfDepot(IReadOnlyDictionary<ItemId, decimal> holds, IReadOnlyDictionary<ItemId, int> stackSizes, int stacks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stacks);
        return new Inventory(InventoryKind.Depot, stacks, holds, stackSizes);
    }

    public static int DepotStacks(IReadOnlyDictionary<ItemId, decimal> holds, IReadOnlyDictionary<ItemId, int> stackSizes) =>
        holds.Where(entry => stackSizes.GetValueOrDefault(entry.Key) > 0)
            .Select(entry => (int)Math.Ceiling(entry.Value / stackSizes[entry.Key]))
            .DefaultIfEmpty(0)
            .Max();

    public bool Takes(ItemId item) => TakesPerMinute(item) > 0;

    public double TakesPerMinute(ItemId item) => Fits(item) ? double.PositiveInfinity : Arriving.GetValueOrDefault(item);

    private bool Fits(ItemId item) => Kind switch
    {
        InventoryKind.Fluid => Holds.Values.Sum() < Size,
        InventoryKind.Depot => StackSizes.GetValueOrDefault(item) is not (> 0 and var stackSize) || Holds.GetValueOrDefault(item) < stackSize * Size,
        _ => SlotsTake(item),
    };

    private bool SlotsTake(ItemId item)
    {
        List<KeyValuePair<ItemId, decimal>> held = [.. Holds.Where(entry => entry.Value > 0)];
        if (held.Any(entry => StackSizes.GetValueOrDefault(entry.Key) <= 0))
        {
            return true;
        }

        decimal used = held.Sum(entry => Math.Ceiling(entry.Value / StackSizes[entry.Key]));
        return used < Size || (Holds.TryGetValue(item, out decimal count) && count % StackSizes[item] != 0);
    }
}
