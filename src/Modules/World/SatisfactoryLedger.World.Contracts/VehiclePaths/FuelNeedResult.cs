using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record FuelNeedResult(
    VehicleStopResult Stop,
    string StationName,
    PointResult Position,
    string Fuel,
    string PerMinute,
    IReadOnlyList<FuelShareResult> Shares);
