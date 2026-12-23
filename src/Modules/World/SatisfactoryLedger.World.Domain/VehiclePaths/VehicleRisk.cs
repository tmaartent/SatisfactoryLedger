using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehicleRisk(
    VehicleRiskKind Kind,
    IReadOnlyList<BuildableId> Vehicles,
    BuildableId SitsAt,
    BuildableId? Stop,
    PointInMetres? Place,
    IReadOnlyList<DesignRiskNumber> Numbers) : IRisk<VehicleRiskKind>
{
    public BuildableId? From { get; init; }

    public bool? FluidStation { get; init; }
}
