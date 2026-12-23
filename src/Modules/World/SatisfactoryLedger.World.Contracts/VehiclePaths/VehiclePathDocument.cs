using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathDocument(
    string Id,
    VehiclePathType Type,
    string Start,
    string End,
    IReadOnlyList<PathVerdictDocument> Verdicts,
    IReadOnlyList<BlockOverlapDocument> Overlaps,
    bool Legacy,
    IReadOnlyList<CurvePointDocument> Curve,
    int? BlockCount = null);
