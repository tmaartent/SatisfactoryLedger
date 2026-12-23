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
                [.. needs.Where(need => need.Unknown is null).Select(NeedOf)],
                VehicleRiskKinds.NotCheckedWithoutTheNeedAt(needs));
        }
    }

    public static Wire.VehiclePathsResult WithTheFlow(this Wire.VehiclePathsResult result, AnalysisDocument analysis)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(analysis);
        return WithFuelStops(
            result,
            [
                .. result.FuelNeeds
                    .Select(need => (Need: need, CouldBring: analysis.CouldBring.GetValueOrDefault(need.Stop.Station!)?.GetValueOrDefault(need.Fuel) ?? 0))
                    .Where(stop => FuelNeeds.CantKeepUp(Rate.FromExactString(stop.Need.PerMinute), stop.CouldBring))
                    .Select(stop => RiskOf(stop.Need, stop.CouldBring)),
            ],
            result.FuelNeedsNotKnownBecause);
    }

    public static Wire.VehiclePathsResult WithoutTheFlow(this Wire.VehiclePathsResult result, string error)
    {
        ArgumentNullException.ThrowIfNull(result);
        return WithFuelStops(result, [], VehicleRiskKinds.NotCheckedWithoutTheFlow(error));
    }

    private static Wire.VehiclePathsResult WithFuelStops(
        Wire.VehiclePathsResult result, IReadOnlyList<Wire.VehicleRiskResult> cantKeepUp, string? notCheckedBecause)
    {
        if (!result.HoldsVehiclePaths)
        {
            return result;
        }

        Dictionary<Wire.VehicleRiskKind, int> rank =
            result.VehicleRisks.Kinds.Select((kind, place) => (kind.Kind, Place: place)).ToDictionary(kind => kind.Kind, kind => kind.Place);
        Wire.VehicleRiskResult[] risks = [.. result.VehicleRisks.Risks.Concat(cantKeepUp).OrderBy(risk => rank[risk.Kind])];
        return result with
        {
            Vehicles = PointingAt(risks, result.Vehicles),
            VehicleRisks = result.VehicleRisks with
            {
                Kinds =
                [
                    .. result.VehicleRisks.Kinds.Select(kind => kind.Kind == Wire.VehicleRiskKind.FuelStopCantKeepUp
                        ? kind with { Count = cantKeepUp.Count, NotCheckedBecause = notCheckedBecause }
                        : kind),
                ],
                Risks = risks,
            },
        };
    }

    private static List<Wire.VehicleResult> PointingAt(IReadOnlyList<Wire.VehicleRiskResult> risks, IEnumerable<Wire.VehicleResult> vehicles)
    {
        ILookup<string, int> risksOf = risks
            .SelectMany((risk, index) => risk.Vehicles.Select(vehicle => (Vehicle: vehicle, Index: index)))
            .ToLookup(concerned => concerned.Vehicle, concerned => concerned.Index, StringComparer.Ordinal);
        return [.. vehicles.Select(vehicle => vehicle with { RiskIndexes = [.. risksOf[vehicle.Id]], RiskCount = risksOf[vehicle.Id].Count() })];
    }

    private static Wire.FuelNeedResult NeedOf(FuelNeed need) => new(
        new Wire.VehicleStopResult(need.Station.DockingNode.Id, need.Station.Id.Id),
        RailShapes.Answered(need.Station.Place),
        need.Fuel!.Id,
        need.PerMinute.ToExactString(),
        [.. need.Shares.Select(share => new Wire.FuelShareResult(share.Vehicle.Id, share.PerMinute.ToExactString()))]);

    private static Wire.VehicleRiskResult RiskOf(Wire.FuelNeedResult need, double couldBring) => new(
        Wire.VehicleRiskKind.FuelStopCantKeepUp,
        [.. need.Shares.Select(share => share.Vehicle)],
        need.Stop.Station!,
        From: null,
        need.Stop,
        need.Position,
        [],
        FluidStation: null,
        [],
        [],
        [],
        new Wire.FuelStopResult(need.Fuel, need.PerMinute, couldBring, need.Shares));

    private static RiskReportResult<Wire.VehiclePathDesignRiskKind, Wire.VehiclePathDesignRiskOrder, Wire.VehiclePathDesignRiskResult> ReportDocumentOf(
        RiskReport<VehiclePathDesignRiskKind, VehiclePathDesignRisk> report) =>
        RiskReports.DocumentOf<VehiclePathDesignRiskKind, VehiclePathDesignRiskOrder, VehiclePathDesignRisk, Wire.VehiclePathDesignRiskKind, Wire.VehiclePathDesignRiskOrder, Wire.VehiclePathDesignRiskResult>(
            report, VehiclePathDesignRiskKinds.Of, RiskOf);

    private static Wire.VehiclePathDesignRiskResult RiskOf(VehiclePathDesignRisk risk) => new(
        risk.Kind.As<Wire.VehiclePathDesignRiskKind>(),
        risk.SitsAt.Id,
        [.. risk.Paths.Select(path => path.Id)],
        risk.Place is { } place ? RailShapes.Answered(place) : null,
        [.. risk.Numbers.Select(PipeResults.NumberOf)],
        risk.Unused,
        risk.Station,
        risk.Way?.As<Wire.DeadEndWay>());

    private static Wire.VehicleRiskResult RiskOf(VehiclePathLayout layout, VehicleRisk risk) => new(
        risk.Kind.As<Wire.VehicleRiskKind>(),
        [.. risk.Vehicles.Select(vehicle => vehicle.Id)],
        risk.SitsAt.Id,
        risk.From is { } from ? StopOf(layout, from) : null,
        risk.Stop is { } stop ? StopOf(layout, stop) : null,
        risk.Place is { } place ? RailShapes.Answered(place) : null,
        [.. risk.Numbers.Select(PipeResults.NumberOf)],
        risk.FluidStation,
        [.. risk.Waits.Select(wait => new Wire.VehicleWaitResult(StopOf(layout, wait.Stop), [.. wait.Vehicles.Select(vehicle => vehicle.Id)]))],
        [.. risk.Docking.Select(vehicle => vehicle.Id)],
        [.. risk.HeldUp.Select(vehicle => vehicle.Id)]);

    private static Wire.VehicleStopResult StopOf(VehiclePathLayout layout, BuildableId stop) => new(stop.Id, layout.StationAt(stop)?.Id.Id);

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
                    [.. leg.Paths.Select(path => path.Id.Id)],
                    leg.Problem is null ? Math.Round(leg.LengthMetres, DecimalsOfAMillimetre) : null,
                    leg.Problem?.As<Wire.VehicleLegProblem>())),
            ],
            route.LengthMetres is { } length ? Math.Round(length, DecimalsOfAMillimetre) : null,
            layout.RoundTripSecondsOf(vehicle),
            [.. layout.Stations.Where(station => Refuelling.RefuelsAt(vehicle, station)).Select(station => station.Id.Id)],
            RiskIndexes: [],
            RiskCount: 0);
    }
}
