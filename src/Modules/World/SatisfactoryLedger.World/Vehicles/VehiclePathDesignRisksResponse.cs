using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehiclePathDesignRisksResponse(
    IReadOnlyList<VehiclePathDesignRiskResponse> Risks,
    IReadOnlyList<RiskKindResponse<VehiclePathDesignRiskKind, VehiclePathDesignRiskOrder>> Kinds,
    string? NotCheckedBecause)
{
    public static VehiclePathDesignRisksResponse From(VehiclePathsResult vehicles) => new(
        [
            .. vehicles.DesignRisks.Risks.Select(risk => new VehiclePathDesignRiskResponse(
                risk.Kind,
                risk.SitsAt,
                risk.Paths,
                DesignRiskPosition.From(risk.Position),
                [.. risk.Numbers.Select(DesignRiskNumber.From)],
                risk.Unused,
                risk.Station,
                risk.Way,
                NearestStationResponse.From(risk.NearestStation))),
        ],
        [.. vehicles.DesignRisks.Kinds.Select(kind => kind.ToResponse())],
        vehicles.DesignRisks.NotCheckedBecause);
}
