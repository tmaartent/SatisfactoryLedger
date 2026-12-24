using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public sealed record TruckStationShape(
    string Id,
    string Name,
    PointResult Place,
    bool Unloads,
    bool Fluid,
    int VehiclePathNetwork,
    bool Unused,
    StationRefuelling Refuelling,
    double? FuelPerMinute,
    string? Fuel,
    IReadOnlyList<string> Cargo,
    IReadOnlyList<string>? FuelInSlot,
    IReadOnlyDictionary<string, decimal>? Holds,
    IReadOnlyList<StoppingVehicle> Vehicles);
