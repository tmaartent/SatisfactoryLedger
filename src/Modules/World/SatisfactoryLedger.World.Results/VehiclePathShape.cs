using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public sealed record VehiclePathShape(
    string Id,
    VehiclePathType Type,
    int VehiclePathNetwork,
    bool Unused,
    bool Legacy,
    VehiclePathCondition Condition,
    IReadOnlyList<PathVerdictDocument> Verdicts,
    IReadOnlyList<CurvePointShape> Curve);
