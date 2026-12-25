namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record Drone(BuildableId Id, BuildableId Home)
{
    public ItemId? Fuel { get; init; }

    public IReadOnlyDictionary<ItemId, decimal> EnergyLeftMegajoules { get; init; } = new Dictionary<ItemId, decimal>();

    public Queueing? Queueing { get; init; }
}
