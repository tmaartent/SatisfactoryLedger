using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehiclePathDesignRisk(
    VehiclePathDesignRiskKind Kind,
    BuildableId SitsAt,
    IReadOnlyList<BuildableId> Paths,
    PointInMetres? Place,
    IReadOnlyList<DesignRiskNumber> Numbers,
    bool Unused) : IRisk<VehiclePathDesignRiskKind>
{
    public string? Station { get; init; }

    public DeadEndWay? Way { get; init; }

    public NearestStation? NearestStation { get; init; }
}
