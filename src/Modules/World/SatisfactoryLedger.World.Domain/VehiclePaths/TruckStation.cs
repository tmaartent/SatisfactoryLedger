using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record TruckStation(BuildableId Id, string Name, BuildableId DockingNode, bool Unloads, bool Fluid, PointInMetres Place)
{
    public IReadOnlyList<StationRecord> Records { get; init; } = [];
}
