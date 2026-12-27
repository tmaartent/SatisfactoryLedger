using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public static class VehiclePathResults
{
    private const int DecimalsOfAMillimetre = 3;

    private const int DecimalsOfAFuelRate = 4;

    extension(Wire.VehiclePathsResult)
    {
        public static Wire.VehiclePathsResult Compute(Wire.VehiclePathsDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);
            bool holdsPaths = document.Layout is not null;
            VehiclePathLayout layout = document.Layout is { } held ? DocumentToVehiclePathLayout.LayoutOf(held) : new VehiclePathLayout([], [], []);
            RiskReport<VehiclePathDesignRiskKind, VehiclePathDesignRisk> designRisks = holdsPaths
                ? VehiclePathDesignRisks.Find(layout)
                : VehiclePathDesignRiskKinds.Ranking.NotChecked<VehiclePathDesignRisk>(VehiclePathDesignRiskKinds.NotCheckedWithoutVehiclePaths);
            RiskReport<VehicleRiskKind, VehicleRisk> vehicleRisks = holdsPaths
                ? VehicleRisks.Find(layout)
                : VehicleRiskKinds.Ranking.NotChecked<VehicleRisk>(VehiclePathDesignRiskKinds.NotCheckedWithoutVehiclePaths);
            RiskReportResult<Wire.VehicleRiskKind, Wire.VehicleRiskOrder, Wire.VehicleRiskResult> vehicleReport =
                RiskReports.DocumentOf<VehicleRiskKind, VehicleRiskOrder, VehicleRisk, Wire.VehicleRiskKind, Wire.VehicleRiskOrder, Wire.VehicleRiskResult>(
                    vehicleRisks, VehicleRiskKinds.Of, risk => RiskOf(layout, risk));
            IReadOnlyList<FuelNeed> needs = FuelNeeds.Of(layout);
            return new Wire.VehiclePathsResult(
                Wire.VehiclePathsResult.CurrentVersion,
                holdsPaths,
                PointingAt(vehicleReport.Risks, layout.Vehicles.Select(vehicle => ResultOf(layout, vehicle))),
                ReportDocumentOf(designRisks),
                vehicleReport,
                [.. needs.OfType<FuelNeed.Known>().Select(NeedOf)],
                VehicleRiskKinds.NotCheckedWithoutTheNeedAt(needs),
                FlowAnalysisPending: holdsPaths);
        }
    }

    public static Wire.VehiclePathsResult WithTheFlow(this Wire.VehiclePathsResult result, AnalysisDocument? analysis, string? error)
    {
        ArgumentNullException.ThrowIfNull(result);
        return !result.HoldsVehiclePaths ? result
            : analysis is not null ? WithFuelStops(result, analysis.CouldBring)
            : error is not null ? WithFuelStops(result, [], VehicleRiskKinds.NotCheckedWithoutTheFlow(error))
            : result;
    }

    private static Wire.VehiclePathsResult WithFuelStops(Wire.VehiclePathsResult result, IReadOnlyDictionary<string, CouldBringDocument> couldBring)
    {
        var tooLittle = result.FuelNeeds
            .Select(need => (Need: need, Belts: couldBring.GetValueOrDefault(need.Stop.Station!)))
            .Select(stop => (stop.Need, PerMinute: stop.Belts?.PerMinute.GetValueOrDefault(stop.Need.Fuel) ?? 0, stop.Belts?.Unreliable))
            .Where(stop => FuelNeeds.CantKeepUp(Rate.FromExactString(stop.Need.PerMinute), stop.PerMinute))
            .ToList();
        string? unreliable = VehicleRiskKinds.NotCheckedWithoutAReliableFigureAt(
            tooLittle.Where(stop => stop.Unreliable is not null).Select(stop => (stop.Need.Stop.Name!, stop.Unreliable!.Value.As<Domain.Flow.Objects.CouldBringUnreliable>())));
        string[] notChecked = [.. new[] { result.FuelNeedsNotKnownBecause, unreliable }.OfType<string>()];
        return WithFuelStops(
            result,
            [.. tooLittle.Where(stop => stop.Unreliable is null).Select(stop => RiskOf(stop.Need, stop.PerMinute))],
            notChecked.Length > 0 ? string.Join('\n', notChecked) : null);
    }

    private static Wire.VehiclePathsResult WithFuelStops(
        Wire.VehiclePathsResult result, IReadOnlyList<Wire.VehicleRiskResult> cantKeepUp, string? notCheckedBecause)
    {
        RiskReportResult<Wire.VehicleRiskKind, Wire.VehicleRiskOrder, Wire.VehicleRiskResult> vehicleRisks =
            result.VehicleRisks.WithRisksOf(Wire.VehicleRiskKind.FuelStopCantKeepUp, cantKeepUp, notCheckedBecause, risk => risk.Kind);
        return result with { Vehicles = PointingAt(vehicleRisks.Risks, result.Vehicles), VehicleRisks = vehicleRisks, FlowAnalysisPending = false };
    }

    private static List<Wire.VehicleResult> PointingAt(IReadOnlyList<Wire.VehicleRiskResult> risks, IEnumerable<Wire.VehicleResult> vehicles)
    {
        ILookup<string, int> risksOf = RiskReports.IndexesBy(risks, risk => risk.Vehicles);
        return [.. vehicles.Select(vehicle => vehicle with { RiskIndexes = [.. risksOf[vehicle.Id]] })];
    }

    private static Wire.FuelNeedResult NeedOf(FuelNeed.Known need) => new(
        StopAt(need.Station),
        RailShapes.Answered(need.Station.Place),
        need.Fuel.Id,
        need.PerMinute.ToExactString(),
        [.. need.Shares.Select(share => new Wire.FuelShareResult(share.Vehicle.Id, share.PerMinute.ToExactString()))]);

    private static Wire.VehicleRiskResult RiskOf(Wire.FuelNeedResult need, double couldBring) => new(
        Wire.VehicleRiskKind.FuelStopCantKeepUp,
        [.. need.Shares.Select(share => share.Vehicle)],
        need.Stop.Station!,
        From: null,
        need.Stop,
        RouteStops: [],
        need.Position,
        Numbers:
        [
            FuelPerMinute("needed", Rate.FromExactString(need.PerMinute).ToDouble()),
            FuelPerMinute("the belts could bring", couldBring),
        ],
        FluidStation: null,
        Waits: [],
        Docking: [],
        HeldUp: [],
        FuelStop: need);

    private static DesignRiskNumberDocument FuelPerMinute(string name, double items) => new(name, Math.Round(items, DecimalsOfAFuelRate), "items/min");

    private static RiskReportResult<Wire.VehiclePathDesignRiskKind, Wire.VehiclePathDesignRiskOrder, Wire.VehiclePathDesignRiskResult> ReportDocumentOf(
        RiskReport<VehiclePathDesignRiskKind, VehiclePathDesignRisk> report) =>
        RiskReports.DocumentOf<VehiclePathDesignRiskKind, VehiclePathDesignRiskOrder, VehiclePathDesignRisk, Wire.VehiclePathDesignRiskKind, Wire.VehiclePathDesignRiskOrder, Wire.VehiclePathDesignRiskResult>(
            report, VehiclePathDesignRiskKinds.Of, RiskOf);

    private static Wire.VehiclePathDesignRiskResult RiskOf(VehiclePathDesignRisk risk) => new(
        risk.Kind.As<Wire.VehiclePathDesignRiskKind>(),
        risk.SitsAt.Id,
        [.. risk.Paths.Select(path => path.Id)],
        risk.Place is { } place ? RailShapes.Answered(place) : null,
        [.. risk.Numbers.Select(RiskReports.NumberOf)],
        risk.Unused,
        risk.Station,
        risk.Way?.As<Wire.DeadEndWay>(),
        RiskReports.NearestStationOf(risk.NearestStation));

    private static Wire.VehicleRiskResult RiskOf(VehiclePathLayout layout, VehicleRisk risk) => new(
        risk.Kind.As<Wire.VehicleRiskKind>(),
        [.. risk.Vehicles.Select(vehicle => vehicle.Id)],
        risk.SitsAt.Id,
        risk.From is { } from ? StopOf(layout, from) : null,
        risk.Stop is { } stop ? StopOf(layout, stop) : null,
        [.. risk.RouteStops.Select(routeStop => StopOf(layout, routeStop))],
        risk.Place is { } place ? RailShapes.Answered(place) : null,
        [.. risk.Numbers.Select(RiskReports.NumberOf)],
        risk.FluidStation,
        [.. risk.Waits.Select(wait => new Wire.VehicleWaitResult(StopOf(layout, wait.Stop), [.. wait.Vehicles.Select(vehicle => vehicle.Id)]))],
        [.. risk.Docking.Select(vehicle => vehicle.Id)],
        [.. risk.HeldUp.Select(vehicle => vehicle.Id)]);

    private static Wire.VehicleStopResult StopOf(VehiclePathLayout layout, BuildableId stop) =>
        layout.StationAt(stop) is { } station ? StopAt(station) : new Wire.VehicleStopResult(stop.Id, Station: null, Name: null, Fluid: null);

    private static Wire.VehicleStopResult StopAt(TruckStation station) => new(station.DockingNode.Id, station.Id.Id, station.Name, station.Fluid);

    private static Wire.VehicleResult ResultOf(VehiclePathLayout layout, Vehicle vehicle)
    {
        VehicleRoute route = layout.RouteOf(vehicle);
        return new Wire.VehicleResult(
            vehicle.Id.Id,
            vehicle.Type.As<Wire.VehicleType>(),
            vehicle.Name,
            vehicle.ErrorWording,
            vehicle.Fuel?.Id,
            [.. vehicle.Stops.Select(stop => StopOf(layout, stop))],
            [
                .. route.Legs.Select(leg => new Wire.VehicleLegResult(
                    StopOf(layout, leg.From),
                    StopOf(layout, leg.To),
                    [.. leg.Paths.Select(path => path.Id.Id)],
                    leg.Problem is null ? Math.Round(leg.LengthMetres, DecimalsOfAMillimetre) : null,
                    leg.Problem?.As<Wire.VehicleLegProblem>())),
            ],
            route.LengthMetres is { } length ? Math.Round(length, DecimalsOfAMillimetre) : null,
            layout.RoundTripSecondsOf(vehicle),
            [.. layout.Stations.Where(station => Refuelling.RefuelsAt(vehicle, station)).Select(StopAt)],
            RiskIndexes: []);
    }
}
