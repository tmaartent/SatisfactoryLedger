using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehicleRisks
{
    public static RiskReport<VehicleRiskKind, VehicleRisk> Find(VehiclePathLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        Vehicle[] vehicles = [.. layout.Vehicles.OrderBy(vehicle => vehicle.Id.Id, StringComparer.Ordinal)];
        return VehicleRiskKinds.Ranking.Checked([.. NotEnoughStations(layout, vehicles), .. UnreachableStations(layout, vehicles), .. IncompatibleStations(layout, vehicles)]);
    }

    private static IEnumerable<VehicleRisk> NotEnoughStations(VehiclePathLayout layout, Vehicle[] vehicles) =>
        vehicles
            .Where(vehicle => vehicle.Stops.Count < 2)
            .Select(vehicle => (Vehicle: vehicle.Id, Only: vehicle.Stops is [BuildableId only] ? only : null, vehicle.Stops.Count))
            .Select(stops => new VehicleRisk(
                VehicleRiskKind.NotEnoughStations,
                [stops.Vehicle],
                stops.Only is null ? stops.Vehicle : SiteOf(layout, stops.Only),
                stops.Only,
                stops.Only is null ? null : PlaceOf(layout, stops.Only),
                [DesignRiskNumber.Counted(stops.Count, "stop", "stops")]));

    private static IEnumerable<VehicleRisk> UnreachableStations(VehiclePathLayout layout, Vehicle[] vehicles) =>
        vehicles
            .SelectMany(vehicle => layout.RouteOf(vehicle).Legs
                .Select((leg, index) => (leg.Problem, From: vehicle.Stops[index], To: vehicle.Stops[(index + 1) % vehicle.Stops.Count], Vehicle: vehicle.Id)))
            .Where(leg => leg.Problem == VehicleLegProblem.NoWay)
            .GroupBy(leg => (leg.From, leg.To), leg => leg.Vehicle)
            .Select(leg => new VehicleRisk(VehicleRiskKind.StationUnreachable, [.. leg.Distinct()], SiteOf(layout, leg.Key.To), leg.Key.To, PlaceOf(layout, leg.Key.To), [])
            {
                From = leg.Key.From,
            });

    private static IEnumerable<VehicleRisk> IncompatibleStations(VehiclePathLayout layout, Vehicle[] vehicles) =>
        vehicles
            .SelectMany(vehicle => vehicle.Stops.Distinct().Select(stop => (Station: layout.StationAt(stop), Vehicle: vehicle)))
            .Where(visit => visit.Station is { } station && station.Fluid != visit.Vehicle.CarriesFluid)
            .GroupBy(visit => visit.Station!, visit => visit.Vehicle.Id)
            .Select(visits => new VehicleRisk(VehicleRiskKind.IncompatibleStation, [.. visits], visits.Key.Id, visits.Key.DockingNode, visits.Key.Place, [])
            {
                FluidStation = visits.Key.Fluid,
            });

    private static BuildableId SiteOf(VehiclePathLayout layout, BuildableId stop) => layout.StationAt(stop)?.Id ?? stop;

    private static PointInMetres? PlaceOf(VehiclePathLayout layout, BuildableId stop) =>
        layout.StationAt(stop)?.Place ?? layout.NodePlaces.GetValueOrDefault(stop);
}
