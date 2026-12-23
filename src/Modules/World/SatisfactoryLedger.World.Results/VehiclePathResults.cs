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
            if (document.Layout is not { } layoutDocument)
            {
                return new Wire.VehiclePathsResult(
                    Wire.VehiclePathsResult.CurrentVersion,
                    HoldsVehiclePaths: false,
                    [],
                    ReportDocumentOf(VehiclePathDesignRiskKinds.Ranking.NotChecked<VehiclePathDesignRisk>(VehiclePathDesignRiskKinds.NotCheckedWithoutVehiclePaths)));
            }

            VehiclePathLayout layout = DocumentToVehiclePathLayout.LayoutOf(layoutDocument);
            return new Wire.VehiclePathsResult(
                Wire.VehiclePathsResult.CurrentVersion,
                HoldsVehiclePaths: true,
                [.. layout.Vehicles.Select(vehicle => ResultOf(layout, vehicle))],
                ReportDocumentOf(VehiclePathDesignRisks.Find(layout)));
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

    private static Wire.VehicleResult ResultOf(VehiclePathLayout layout, Vehicle vehicle)
    {
        VehicleRoute route = layout.RouteOf(vehicle);
        return new Wire.VehicleResult(
            vehicle.Id.Id,
            vehicle.Type.As<Wire.VehicleType>(),
            vehicle.Name,
            vehicle.ErrorWording,
            vehicle.Fuel?.Id,
            [.. vehicle.Stops.Select(stop => new Wire.VehicleStopResult(stop.Id, layout.StationAt(stop)?.Id.Id))],
            [
                .. route.Legs.Select(leg => new Wire.VehicleLegResult(
                    [.. leg.Paths.Select(path => path.Id.Id)],
                    leg.Problem is null ? Math.Round(leg.LengthMetres, DecimalsOfAMillimetre) : null,
                    leg.Problem?.As<Wire.VehicleLegProblem>())),
            ],
            route.LengthMetres is { } length ? Math.Round(length, DecimalsOfAMillimetre) : null,
            layout.RoundTripSecondsOf(vehicle),
            [.. layout.Stations.Where(station => Refuelling.RefuelsAt(vehicle, station)).Select(station => station.Id.Id)]);
    }
}
