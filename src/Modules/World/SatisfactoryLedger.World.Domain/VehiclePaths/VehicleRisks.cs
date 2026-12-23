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
        bool holdsBlocks = layout.Paths.All(path => path.Legacy || path.BlockCount is not null);
        return VehicleRiskKinds.Ranking.Checked(
            [
                .. NotEnoughStations(layout, vehicles),
                .. UnreachableStations(layout, vehicles),
                .. NoFuelOnTheRoutes(layout, vehicles),
                .. IncompatibleStations(layout, vehicles),
                .. holdsBlocks ? WaitCyclesAtIntersections(layout, vehicles) : [],
                .. StationsOnThroughPaths(layout, vehicles),
            ],
            notChecked: new (VehicleRiskKind Kind, string? Why)[]
                {
                    (VehicleRiskKind.NoFuelOnTheRoute, WhyFuelIsntChecked(layout, vehicles)),
                    (VehicleRiskKind.FuelStopCantKeepUp, VehicleRiskKinds.NotCheckedWhileTheFlowIsWorkedOut),
                    (VehicleRiskKind.WaitCycleAtIntersections, WhyWaitCyclesArentChecked(layout, vehicles, holdsBlocks)),
                }
                .Where(reason => reason.Why is not null)
                .ToDictionary(reason => reason.Kind, reason => reason.Why!));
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

    private static IEnumerable<VehicleRisk> NoFuelOnTheRoutes(VehiclePathLayout layout, Vehicle[] vehicles) =>
        vehicles
            .Where(vehicle => CanRefuelOnTheRoute(layout, vehicle) == false)
            .Select(vehicle => new VehicleRisk(
                VehicleRiskKind.NoFuelOnTheRoute,
                [vehicle.Id],
                SiteOf(layout, vehicle.Stops[0]),
                vehicle.Stops[0],
                PlaceOf(layout, vehicle.Stops[0]),
                [DesignRiskNumber.Counted(vehicle.Stops.Count, "stop", "stops")]));

    private static bool? CanRefuelOnTheRoute(VehiclePathLayout layout, Vehicle vehicle)
    {
        if (vehicle.Type == VehicleType.FactoryCart || vehicle.Stops.Count == 0)
        {
            return true;
        }

        bool?[] atItsStops = [.. vehicle.Stops.Select(layout.StationAt).Select(station => station is null ? false : station.CanRefuel)];
        return atItsStops.Contains(true) ? true : atItsStops.Contains(null) ? null : false;
    }

    private static string? WhyFuelIsntChecked(VehiclePathLayout layout, Vehicle[] vehicles)
    {
        int skipped = vehicles.Count(vehicle => CanRefuelOnTheRoute(layout, vehicle) is null);
        return skipped > 0 ? VehicleRiskKinds.NotCheckedWithoutTheFuelAtItsStops(skipped) : null;
    }

    private static IEnumerable<VehicleRisk> IncompatibleStations(VehiclePathLayout layout, Vehicle[] vehicles) =>
        vehicles
            .SelectMany(vehicle => vehicle.Stops.Distinct().Select(stop => (Station: layout.StationAt(stop), Vehicle: vehicle)))
            .Where(visit => visit.Station is { } station && station.Fluid != visit.Vehicle.CarriesFluid)
            .GroupBy(visit => visit.Station!, visit => visit.Vehicle.Id)
            .Select(visits => new VehicleRisk(VehicleRiskKind.IncompatibleStation, [.. visits], visits.Key.Id, visits.Key.DockingNode, visits.Key.Place, [])
            {
                FluidStation = visits.Key.Fluid,
            });

    private static IEnumerable<VehicleRisk> WaitCyclesAtIntersections(VehiclePathLayout layout, Vehicle[] vehicles) =>
        VehicleWaitCycles.Of(layout, vehicles)
            .Select(waits => (Waits: waits, waits[0].Stop, Vehicles: waits.SelectMany(wait => wait.Vehicles).Distinct().ToList()))
            .Select(cycle => new VehicleRisk(
                VehicleRiskKind.WaitCycleAtIntersections,
                cycle.Vehicles,
                SiteOf(layout, cycle.Stop),
                cycle.Stop,
                PlaceOf(layout, cycle.Stop),
                [DesignRiskNumber.Counted(cycle.Waits.Count, "stop", "stops"), DesignRiskNumber.Counted(cycle.Vehicles.Count, "vehicle", "vehicles")])
            {
                Waits = cycle.Waits,
            });

    private static IEnumerable<VehicleRisk> StationsOnThroughPaths(VehiclePathLayout layout, Vehicle[] vehicles)
    {
        ILookup<BuildableId, BuildableId> dockingAt = VehiclesAt(vehicles, vehicle => layout.RouteOf(vehicle).Legs
            .Select((leg, index) => (leg.Problem, To: vehicle.Stops[(index + 1) % vehicle.Stops.Count]))
            .Where(leg => leg.Problem is null)
            .Select(leg => leg.To));
        ILookup<BuildableId, BuildableId> passing = VehiclesAt(vehicles, vehicle => layout.RouteOf(vehicle).Legs
            .SelectMany(leg => leg.Paths.SkipLast(1))
            .Select(path => path.End));
        return layout.Stations
            .OrderBy(station => station.Id.Id, StringComparer.Ordinal)
            .Select(station => (
                Station: station,
                Docking: ThatMeetAnother(dockingAt[station.DockingNode], passing[station.DockingNode]),
                HeldUp: ThatMeetAnother(passing[station.DockingNode], dockingAt[station.DockingNode])))
            .Where(through => through.HeldUp.Count > 0)
            .Select(through => new VehicleRisk(
                VehicleRiskKind.StationOnThroughPath,
                [.. through.Docking.Union(through.HeldUp)],
                through.Station.Id,
                through.Station.DockingNode,
                through.Station.Place,
                [])
            {
                Docking = through.Docking,
                HeldUp = through.HeldUp,
            });
    }

    private static List<BuildableId> ThatMeetAnother(IEnumerable<BuildableId> vehicles, IEnumerable<BuildableId> met) =>
        [.. vehicles.Where(vehicle => met.Any(other => other != vehicle))];

    private static ILookup<BuildableId, BuildableId> VehiclesAt(Vehicle[] vehicles, Func<Vehicle, IEnumerable<BuildableId>> nodesOf) =>
        vehicles.SelectMany(vehicle => nodesOf(vehicle).Distinct().Select(node => (Node: node, Vehicle: vehicle.Id))).ToLookup(at => at.Node, at => at.Vehicle);

    private static string? WhyWaitCyclesArentChecked(VehiclePathLayout layout, Vehicle[] vehicles, bool holdsBlocks)
    {
        if (!holdsBlocks)
        {
            return VehicleRiskKinds.NotCheckedWithoutPathBlocks;
        }

        int legacy = vehicles.SelectMany(vehicle => layout.RouteOf(vehicle).Legs).SelectMany(leg => leg.Paths).Where(path => path.Legacy).DistinctBy(path => path.Id).Count();
        return legacy > 0 ? VehicleRiskKinds.SkippedLegacyPaths(legacy) : null;
    }

    private static BuildableId SiteOf(VehiclePathLayout layout, BuildableId stop) => layout.StationAt(stop)?.Id ?? stop;

    private static PointInMetres? PlaceOf(VehiclePathLayout layout, BuildableId stop) =>
        layout.StationAt(stop)?.Place ?? layout.NodePlaces.GetValueOrDefault(stop);
}
