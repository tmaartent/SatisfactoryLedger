using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DronesResponse(
    bool HoldsDrones,
    IReadOnlyList<DroneResponse> Drones,
    IReadOnlyList<PortRisksResponse> Ports,
    IReadOnlyList<DroneRiskResponse> Risks,
    IReadOnlyList<RiskKindResponse<DroneRiskKind, DroneRiskOrder>> RiskKinds,
    string? RisksNotCheckedBecause)
{
    public static DronesResponse From(DronesResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new DronesResponse(
            result.HoldsDrones,
            [.. result.Drones.Select(DroneResponse.From)],
            [.. result.Ports.Select(port => new PortRisksResponse(DronePortResponse.From(port.Port), port.CanRefuel, port.RiskIndexes))],
            [.. result.DroneRisks.Risks.Select(risk => new DroneRiskResponse(risk.Kind, DronePortResponse.From(risk.Port), [.. risk.Numbers.Select(DesignRiskNumber.From)]))],
            [.. result.DroneRisks.Kinds.Select(kind => kind.ToResponse())],
            result.DroneRisks.NotCheckedBecause);
    }
}
