using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Drones;
using SatisfactoryLedger.World.Domain.Risks;

using Wire = SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Results;

public static class DroneResults
{
    extension(Wire.DronesResult)
    {
        public static Wire.DronesResult Compute(Wire.DronesDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);
            bool holdsDrones = document.Layout is not null;
            DroneLayout layout = document.Layout is { } held ? DocumentToDroneLayout.LayoutOf(held) : new DroneLayout([], []);
            RiskReport<DroneRiskKind, DroneRisk> report = holdsDrones
                ? DroneRisks.Find(layout)
                : DroneRiskKinds.Ranking.NotChecked<DroneRisk>(DroneRiskKinds.NotCheckedWithoutDrones);
            ILookup<BuildableId, int> onDrones = RiskReports.IndexesBy(report.Risks, risk => risk.Drones);
            ILookup<BuildableId, int> underPorts = RiskReports.IndexesBy(report.Risks, IReadOnlyList<BuildableId> (risk) => risk.UnderThePort ? [risk.Port] : []);
            ILookup<BuildableId, int> basedAt = RiskReports.IndexesBy(layout.Drones, IReadOnlyList<BuildableId> (drone) => [drone.Home]);
            ILookup<BuildableId, int> flyingInto = RiskReports.IndexesBy(layout.Drones, IReadOnlyList<BuildableId> (drone) => layout.FlightOf(drone) is { } flight ? [flight.Paired] : []);
            ILookup<BuildableId, int> queueingAt = RiskReports.IndexesBy(layout.Drones, IReadOnlyList<BuildableId> (drone) => drone.Queueing is { } queueing ? [queueing.Port] : []);
            return new Wire.DronesResult(
                Wire.DronesResult.CurrentVersion,
                holdsDrones,
                [.. layout.Drones.Select(drone => ResultOf(layout, drone, [.. onDrones[drone.Id]]))],
                [
                    .. layout.Ports.Select(port => new Wire.DronePortResult(
                        port.Id.Id,
                        port.Name,
                        RoundedPoint.Of(port.Place),
                        port.Route is { } route ? PortOf(layout, route.Paired) : null,
                        port.Route?.DistanceMetres,
                        port.CanRefuel,
                        [.. basedAt[port.Id]],
                        [.. flyingInto[port.Id]],
                        [.. queueingAt[port.Id]],
                        [.. underPorts[port.Id]])),
                ],
                RiskReports.DocumentOf<DroneRiskKind, DroneRiskOrder, DroneRisk, Wire.DroneRiskKind, Wire.DroneRiskOrder, Wire.DroneRiskResult>(
                    report, DroneRiskKinds.Of, risk => new Wire.DroneRiskResult(risk.Kind.As<Wire.DroneRiskKind>(), PortOf(layout, risk.Port), [.. risk.Numbers.Select(RiskReports.NumberOf)])));
        }
    }

    private static Wire.DroneResult ResultOf(DroneLayout layout, Drone drone, IReadOnlyList<int> riskIndexes) => new(
        drone.Id.Id,
        PortOf(layout, drone.Home),
        layout.FlightOf(drone) is { } flight ? PortOf(layout, flight.Paired) : null,
        drone.Queueing is { } queueing ? new Wire.QueueingResult(PortOf(layout, queueing.Port), queueing.Seconds) : null,
        riskIndexes);

    private static Wire.DronePortReferenceResult PortOf(DroneLayout layout, BuildableId id)
    {
        DronePort port = layout.PortOf(id);
        return new(port.Id.Id, port.Name, RoundedPoint.Of(port.Place));
    }
}
