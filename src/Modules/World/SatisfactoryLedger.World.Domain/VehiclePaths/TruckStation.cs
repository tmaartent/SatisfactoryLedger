using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record TruckStation(BuildableId Id, string Name, BuildableId DockingNode, bool Unloads, bool Fluid, PointInMetres Place)
{
    public IReadOnlyList<StationRecord> Records { get; init; } = [];

    public string? ClassName { get; init; }

    public double? Yaw { get; init; }

    public StationFuel? Fuel { get; init; }

    public bool? CanRefuel { get; init; }

    public StationRecord? RecordOf(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        return Records.FirstOrDefault(record => record.Vehicle == vehicle.Id);
    }
}
