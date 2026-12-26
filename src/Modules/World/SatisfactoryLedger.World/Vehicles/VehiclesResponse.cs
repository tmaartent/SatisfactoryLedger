using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehiclesResponse(
    bool HoldsVehiclePaths,
    IReadOnlyList<VehicleResponse> Vehicles,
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
            [.. result.Vehicles.Select(vehicle => VehicleOf(vehicle, result.VehicleRisks.Risks))],
            [.. result.VehicleRisks.Kinds.Select(kind => kind.ToResponse())],
            result.VehicleRisks.NotCheckedBecause,
            result.FlowAnalysisPending);
    }

    private static VehicleResponse VehicleOf(VehicleResult vehicle, IReadOnlyList<VehicleRiskResult> risks) => new(
        vehicle.Id,
        vehicle.Type,
        vehicle.Name,
        vehicle.Error,
        vehicle.Fuel,
        [.. vehicle.Stops.Select(StopOf)],
        [.. vehicle.Legs.Select(leg => new VehicleLegResponse(StopOf(leg.From), StopOf(leg.To), leg.Paths, leg.LengthMetres, leg.Problem))],
        vehicle.RouteLengthMetres,
        vehicle.RoundTripSeconds is { } seconds ? (double)seconds : null,
        vehicle.RefuelsAt,
        [.. vehicle.RiskIndexes.Select(index => RiskOf(risks[index]))],
        vehicle.RiskIndexes.Count);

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

    private static FuelStopResponse FuelStopOf(FuelStopResult stop) => new(
        stop.Need.Fuel,
        PerMinute(stop.Need.PerMinute),
        Math.Round(stop.CouldBringPerMinute, RateDecimals),
        [.. stop.Need.Shares.Select(share => new FuelShareResponse(share.Vehicle, PerMinute(share.PerMinute)))]);

    private static double PerMinute(string exact) => Math.Round(Rate.FromExactString(exact).ToDouble(), RateDecimals);

    private static VehicleStopResponse StopOf(VehicleStopResult stop) => new(stop.Node, stop.Station, stop.Name);
}
