namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record StationFuel(IReadOnlyList<ItemId> InSlot, BuildableId? Belt)
{
    public bool CanRefuel(WorldGraph world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return InSlot.Count > 0 || (Belt is not null && BringsFuel(world, Belt));
    }

    private static bool BringsFuel(WorldGraph world, BuildableId belt) =>
        (world.Find(belt) is Logistics last && last.Carrying.Values.Any(amount => amount > 0)) || world.OnTheLinesInto(belt).Count > 0;
}
