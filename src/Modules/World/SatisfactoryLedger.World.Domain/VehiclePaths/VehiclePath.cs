using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehiclePath(
    BuildableId Id,
    VehiclePathType Type,
    BuildableId Start,
    BuildableId End,
    IReadOnlyList<PathVerdict> Verdicts,
    IReadOnlyList<BlockOverlap> Overlaps,
    bool Legacy,
    IReadOnlyList<CurvePoint> Curve,
    int? BlockCount);
