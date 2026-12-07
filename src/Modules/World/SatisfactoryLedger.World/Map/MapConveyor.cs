using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapConveyor(
    string Id,
    string ClassName,
    MapConveyorKind Kind,
    IReadOnlyList<CurvePointDocument> Curve,
    IReadOnlyDictionary<string, decimal>? Contents,
    int LooseEnds,
    double? HeadLiftToSpare = null);