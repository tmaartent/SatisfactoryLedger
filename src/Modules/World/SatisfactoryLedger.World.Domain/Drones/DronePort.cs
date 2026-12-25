using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record DronePort(BuildableId Id, string Name, PointInMetres Place)
{
    public ItemId? FuelInSlot { get; init; }

    public DroneRoute? Route { get; init; }
}
