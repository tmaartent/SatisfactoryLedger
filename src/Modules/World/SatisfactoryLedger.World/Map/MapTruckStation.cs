using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Rails;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapTruckStation(
    string Id,
    string Name,
    TrackPosition Place,
    bool Unloads,
    bool Fluid,
    int VehiclePathNetwork,
    bool Unused,
    StationRefuelling Refuelling,
    double? FuelPerMinute,
    string? Fuel,
    IReadOnlyList<StoppingVehicle> Vehicles);
