using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record TruckStationDocument(
    string Id,
    string Name,
    string DockingNode,
    bool Unloads,
    bool Fluid,
    PositionDocument Place,
    IReadOnlyList<StationRecordDocument>? Records = null,
    string? ClassName = null,
    double? Yaw = null,
    StationFuelDocument? Fuel = null,
    bool? CanRefuel = null);
