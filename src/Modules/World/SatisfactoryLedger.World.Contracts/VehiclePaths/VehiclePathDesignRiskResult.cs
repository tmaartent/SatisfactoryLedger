using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathDesignRiskResult(
    VehiclePathDesignRiskKind Kind,
    string SitsAt,
    IReadOnlyList<string> Paths,
    PointResult? Position,
    IReadOnlyList<DesignRiskNumberDocument> Numbers,
    bool Unused,
    string? Station,
    DeadEndWay? Way);
