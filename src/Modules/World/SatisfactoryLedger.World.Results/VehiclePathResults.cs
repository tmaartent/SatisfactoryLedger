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
            ILookup<BuildableId, int> risksOf = vehicleRisks.Risks
                .SelectMany((risk, index) => risk.Vehicles.Select(vehicle => (Vehicle: vehicle, Index: index)))
                .ToLookup(concerned => concerned.Vehicle, concerned => concerned.Index);
            return new Wire.VehiclePathsResult(
                Wire.VehiclePathsResult.CurrentVersion,
                holdsPaths,
                [.. layout.Vehicles.Select(vehicle => ResultOf(layout, vehicle, [.. risksOf[vehicle.Id]]))],
                ReportDocumentOf(designRisks),
                RiskReports.DocumentOf<VehicleRiskKind, VehicleRiskOrder, VehicleRisk, Wire.VehicleRiskKind, Wire.VehicleRiskOrder, Wire.VehicleRiskResult>(
                    vehicleRisks, VehicleRiskKinds.Of, risk => RiskOf(layout, risk)));
        }
    }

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

    private static Wire.VehicleResult ResultOf(VehiclePathLayout layout, Vehicle vehicle, IReadOnlyList<int> riskIndexes)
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
            riskIndexes,
            riskIndexes.Count);
    }
}
