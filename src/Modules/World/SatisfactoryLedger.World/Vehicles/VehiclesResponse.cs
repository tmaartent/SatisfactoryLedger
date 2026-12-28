using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Results;

using static SatisfactoryLedger.World.Domain.VehiclePaths.VehicleLegProblemWording;
using static SatisfactoryLedger.World.Domain.VehiclePaths.VehicleTypeName;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehiclesResponse(
    bool HoldsVehiclePaths,
    IReadOnlyList<VehicleResponse> Vehicles,
    IReadOnlyList<VehicleRiskResponse> VehicleRisks,
    IReadOnlyList<RiskKindResponse<VehicleRiskKind, VehicleRiskOrder>> VehicleRiskKinds,
    string? VehicleRisksNotCheckedBecause,
    bool FlowAnalysisPending)
{
    private const int RateDecimals = 4;

    public static VehiclesResponse From(VehiclePathsResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new VehiclesResponse(
            result.HoldsVehiclePaths,
            [.. result.Vehicles.Select(VehicleOf)],
            [.. result.VehicleRisks.Risks.Select(RiskOf)],
            [.. result.VehicleRisks.Kinds.Select(kind => kind.ToResponse())],
            result.VehicleRisks.NotCheckedBecause,
            result.FlowAnalysisPending);
    }

    private static VehicleResponse VehicleOf(VehicleResult vehicle) => new(
        vehicle.Id,
        vehicle.Type,
        vehicle.Type.As<Domain.VehiclePaths.VehicleType>().Name,
        vehicle.Name,
        vehicle.Error,
        vehicle.Fuel,
        [.. vehicle.Stops.Select(StopOf)],
        [.. vehicle.Legs.Select(LegOf)],
        vehicle.RouteLengthMetres,
        vehicle.RoundTripSeconds is { } seconds ? (double)seconds : null,
        [.. vehicle.RefuelsAt.Select(StopOf)],
        vehicle.RiskIndexes);

    private static VehicleLegResponse LegOf(VehicleLegResult leg) => new(
        StopOf(leg.From),
        StopOf(leg.To),
        leg.Paths,
        leg.LengthMetres,
        leg.Problem,
        leg.Problem?.As<Domain.VehiclePaths.VehicleLegProblem>().Wording);

    private static VehicleRiskResponse RiskOf(VehicleRiskResult risk) => new(
        risk.Kind,
        risk.Vehicles,
        risk.SitsAt,
        risk.From is null ? null : StopOf(risk.From),
        risk.Stop is null ? null : StopOf(risk.Stop),
        [.. risk.RouteStops.Select(StopOf)],
        DesignRiskPosition.From(risk.Position),
        [.. risk.Numbers.Select(DesignRiskNumber.From)],
        risk.FluidStation,
        [.. risk.Waits.Select(wait => new VehicleWaitResponse(StopOf(wait.Stop), wait.Vehicles))],
        risk.Docking,
        risk.HeldUp,
        risk.FuelStop is null ? null : FuelStopOf(risk.FuelStop));

    private static FuelStopResponse FuelStopOf(FuelNeedResult need) => new(
        need.Fuel,
        [.. need.Shares.Select(share => new FuelShareResponse(share.Vehicle, PerMinute(share.PerMinute)))]);

    private static double PerMinute(string exact) => Math.Round(Rate.FromExactString(exact).ToDouble(), RateDecimals);

    private static VehicleStopResponse StopOf(VehicleStopResult stop) => new(stop.Node, stop.Station, stop.Name, stop.Fluid);
}
