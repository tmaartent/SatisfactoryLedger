using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Rails;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapVehiclePath(
    string Id,
    VehiclePathType Type,
    int VehiclePathNetwork,
    bool Unused,
    bool Legacy,
    VehiclePathCondition Condition,
    IReadOnlyList<PathVerdictResponse> Verdicts,
    IReadOnlyList<TrackCurvePoint> Curve);
