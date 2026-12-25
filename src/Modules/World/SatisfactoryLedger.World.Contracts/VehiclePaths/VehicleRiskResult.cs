using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleRiskResult(
    VehicleRiskKind Kind,
    IReadOnlyList<string> Vehicles,
    string SitsAt,
    VehicleStopResult? From,
    VehicleStopResult? Stop,
    PointResult? Position,
    IReadOnlyList<DesignRiskNumberDocument> Numbers,
    bool? FluidStation,
    IReadOnlyList<VehicleWaitResult> Waits,
    IReadOnlyList<string> Docking,
    IReadOnlyList<string> HeldUp,
    FuelStopResult? FuelStop = null);
