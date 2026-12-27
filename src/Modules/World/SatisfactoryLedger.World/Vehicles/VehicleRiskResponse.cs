using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehicleRiskResponse(
    VehicleRiskKind Kind,
    IReadOnlyList<string> Vehicles,
    string SitsAt,
    VehicleStopResponse? From,
    VehicleStopResponse? Stop,
    IReadOnlyList<VehicleStopResponse> RouteStops,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    bool? FluidStation,
    IReadOnlyList<VehicleWaitResponse> Waits,
    IReadOnlyList<string> Docking,
    IReadOnlyList<string> HeldUp,
    FuelStopResponse? FuelStop);
