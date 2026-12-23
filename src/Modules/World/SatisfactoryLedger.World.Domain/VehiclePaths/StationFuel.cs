namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record StationFuel(IReadOnlyList<ItemId> InSlot, BuildableId? Belt)
{
    public bool CanRefuel(WorldGraph world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return InSlot.Count > 0 || (Belt is not null && BringsFuel(world, Belt));
    }

    private static bool BringsFuel(WorldGraph world, BuildableId belt) =>
        (world.Find(belt) is Logistics last && HoldsAnything(last)) || world.LinesInto(belt, pastSorters: true).Any(HoldsAnything);

    private static bool HoldsAnything(Logistics line) => line.Carrying.Values.Concat(line.Stock.Values).Any(amount => amount > 0);
}
