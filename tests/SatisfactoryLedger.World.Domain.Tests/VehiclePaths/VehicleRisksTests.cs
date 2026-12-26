using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Domain.Tests.VehiclePaths.VehiclePathLayoutBuilder;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A30")]
public class VehicleRisksTests
{
    private static IReadOnlyList<VehicleRisk> RisksOf(VehiclePathLayoutBuilder layout) => VehicleRisks.Find(layout.Build()).Risks;

    private static IReadOnlyList<VehicleRisk> RisksBesidesFuelOf(VehiclePathLayoutBuilder layout) =>
        [.. RisksOf(layout).Where(risk => risk.Kind != VehicleRiskKind.NoFuelOnTheRoute)];

    [Fact]
    public void A_vehicle_with_one_stop_has_not_enough_stations()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Station("depot", "a", 3, 4).Vehicle("hauler", "a")));

        Assert.Equal((VehicleRiskKind.NotEnoughStations, Id("depot"), Id("a")), (risk.Kind, risk.SitsAt, risk.Stop));
        Assert.Equal([Id("hauler")], risk.Vehicles);
        Assert.Equal(new PointInMetres(3, 4, 0), risk.Place);
        Assert.Equal([new DesignRiskNumber("stop", Count: 1)], risk.Numbers);
    }

    [Fact]
    public void A_vehicle_without_stops_has_not_enough_stations_and_no_place()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder().Vehicle("hauler")));

        Assert.Equal((VehicleRiskKind.NotEnoughStations, Id("hauler"), null, null), (risk.Kind, risk.SitsAt, risk.Stop, risk.Place));
        Assert.Equal([new DesignRiskNumber("stops", Count: 0)], risk.Numbers);
    }

    [Fact]
    public void A_stop_no_path_leads_to_from_the_one_before_is_unreachable()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(
            new VehiclePathLayoutBuilder().Line("b", "a").Station("from", "a").Station("to", "b", 7, 8).Vehicle("hauler", "a", "b")));

        Assert.Equal((VehicleRiskKind.StationUnreachable, Id("to"), Id("a"), Id("b")), (risk.Kind, risk.SitsAt, risk.From, risk.Stop));
        Assert.Equal([Id("hauler")], risk.Vehicles);
        Assert.Equal(new PointInMetres(7, 8, 0), risk.Place);
    }

    [Fact]
    public void The_first_stop_is_unreachable_when_nothing_leads_back_to_it()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder().Line("a", "b", "c").Vehicle("hauler", "a", "b", "c")));

        Assert.Equal((VehicleRiskKind.StationUnreachable, Id("c"), Id("a")), (risk.Kind, risk.From, risk.Stop));
    }

    [Fact]
    public void A_stop_is_unreachable_over_paths_that_dont_take_the_vehicle()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder()
            .Path("out", "a", "b", 10)
            .Path("back", "b", "a", 10, VehiclePathType.Explorer)
            .Vehicle("hauler", VehicleType.Truck, "a", "b")
            .Vehicle("scout", VehicleType.Explorer, "a", "b")));

        Assert.Equal([Id("hauler")], risk.Vehicles);
    }

    [Fact]
    public void A_leg_that_two_vehicles_cant_drive_is_one_risk_of_both()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder().Line("a", "b").Vehicle("first", "a", "b").Vehicle("second", "b", "a")));

        Assert.Equal([Id("first"), Id("second")], risk.Vehicles);
    }

    [Fact]
    public void An_unreachable_stop_without_a_truck_station_sits_at_its_path_node()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder().Line("b", "a").Node("a", 0, 0).Node("b", 5, 6).Vehicle("hauler", "a", "b")));

        Assert.Equal((Id("b"), new PointInMetres(5, 6, 0)), (risk.SitsAt, risk.Place));
    }

    [Fact]
    public void An_exact_tie_leaves_the_leg_unpredictable_and_is_no_risk()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("left", "a", "b", 10).Path("right", "a", "b", 10).Path("back", "b", "a", 10)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Equal([VehicleLegProblem.Tie, null], layout.RouteOf(Assert.Single(layout.Vehicles)).Legs.Select(leg => leg.Problem));
        Assert.DoesNotContain(VehicleRisks.Find(layout).Risks, risk => risk.Kind != VehicleRiskKind.NoFuelOnTheRoute);
    }

    [Theory]
    [InlineData(VehicleType.FluidTruck, false)]
    [InlineData(VehicleType.Truck, true)]
    [InlineData(VehicleType.Tractor, true)]
    public void A_stop_at_a_truck_station_of_the_other_form_is_incompatible(VehicleType vehicle, bool fluidStation)
    {
        VehicleRisk risk = Assert.Single(
            RisksBesidesFuelOf(new VehiclePathLayoutBuilder()
                .Line("a", "b", "a")
                .Station("same", "a", fluid: !fluidStation)
                .Station("other", "b", 7, 8, fluidStation)
                .Vehicle("hauler", vehicle, "a", "b")),
            risk => risk.Kind == VehicleRiskKind.IncompatibleStation);

        Assert.Equal((Id("other"), Id("b"), fluidStation), (risk.SitsAt, risk.Stop, risk.FluidStation));
        Assert.Equal(new PointInMetres(7, 8, 0), risk.Place);
    }

    [Fact]
    public void A_vehicle_none_of_whose_stops_can_refuel_it_has_no_fuel_on_the_route()
    {
        VehicleRisk risk = Assert.Single(RisksOf(OutAndBack(atA: false, atB: false).Vehicle("hauler", "a", "b", "a")));

        Assert.Equal((VehicleRiskKind.NoFuelOnTheRoute, Id("from"), Id("a"), new PointInMetres(3, 4, 0)), (risk.Kind, risk.SitsAt, risk.Stop, risk.Place));
        Assert.Equal([Id("hauler")], risk.Vehicles);
        Assert.Equal([new DesignRiskNumber("stops", Count: 3)], risk.Numbers);
    }

    [Fact]
    public void No_fuel_on_the_route_concerns_every_stop_of_the_vehicle_and_another_risk_only_the_stops_it_names()
    {
        VehicleRisk noFuel = Assert.Single(RisksOf(OutAndBack(atA: false, atB: false).Vehicle("hauler", "a", "b", "a")));
        VehicleRisk oneStop = Assert.Single(RisksBesidesFuelOf(OutAndBack(atA: false, atB: false).Vehicle("hauler", "a")));

        Assert.Equal([Id("a"), Id("b"), Id("a")], noFuel.RouteStops);
        Assert.Empty(oneStop.RouteStops);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(null, true)]
    public void One_stop_that_can_refuel_the_vehicle_is_fuel_on_the_route(bool? atA, bool? atB)
    {
        var report = VehicleRisks.Find(OutAndBack(atA, atB).Vehicle("hauler", "a", "b").Build());

        Assert.Empty(report.Risks);
        Assert.All(KindsTheLayoutTells(report), kind => Assert.Null(kind.NotCheckedBecause));
    }

    [Fact]
    public void A_stop_without_a_truck_station_refuels_nobody()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Vehicle("hauler", "a", "b")));

        Assert.Equal((VehicleRiskKind.NoFuelOnTheRoute, Id("a")), (risk.Kind, risk.SitsAt));
    }

    [Fact]
    public void A_factory_cart_drives_without_fuel()
    {
        Assert.DoesNotContain(
            RisksOf(OutAndBack(atA: false, atB: false).Vehicle("cart", VehicleType.FactoryCart, "a", "b")),
            risk => risk.Kind == VehicleRiskKind.NoFuelOnTheRoute);
    }

    [Fact]
    public void A_vehicle_that_no_stop_is_known_to_refuel_is_not_checked_for_fuel_and_the_others_are()
    {
        var report = VehicleRisks.Find(new VehiclePathLayoutBuilder()
            .Line("a", "b", "a")
            .Station("from", "a", canRefuel: null)
            .Station("to", "b", canRefuel: false)
            .Vehicle("unknown", "a", "b")
            .Vehicle("cart", VehicleType.FactoryCart, "a", "b")
            .Vehicle("dry", "b", "b")
            .Build());

        Assert.Equal([Id("dry")], Assert.Single(report.Risks, risk => risk.Kind == VehicleRiskKind.NoFuelOnTheRoute).Vehicles);
        Assert.Equal(
            "1 vehicle was skipped: the snapshot doesn't hold the fuel at one of its stops. Import the save again to check it.",
            Assert.Single(KindsTheLayoutTells(report), kind => kind.NotCheckedBecause is not null).NotCheckedBecause);
    }

    [Fact]
    public void An_incompatible_station_is_one_risk_of_every_vehicle_of_the_other_form_that_stops_there()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder()
            .Line("a", "b", "a")
            .Station("gas", "a", fluid: true)
            .Vehicle("first", "a", "b", "a", "b")
            .Vehicle("second", "b", "a")));

        Assert.Equal([Id("first"), Id("second")], risk.Vehicles);
    }

    [Fact]
    public void A_round_trip_between_stations_of_its_own_form_has_no_risks()
    {
        Assert.Empty(RisksBesidesFuelOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Station("from", "a").Station("to", "b").Vehicle("hauler", "a", "b")));
    }

    [Fact]
    public void The_kinds_come_in_the_rules_order_each_with_its_count()
    {
        var report = VehicleRisks.Find(new VehiclePathLayoutBuilder()
            .Line("a", "b")
            .Station("gas", "a", fluid: true)
            .Vehicle("lost", "a", "b")
            .Vehicle("short", "b")
            .Vehicle("idle")
            .Build());

        Assert.Equal(
            [
                (VehicleRiskKind.NotEnoughStations, 2),
                (VehicleRiskKind.StationUnreachable, 1),
                (VehicleRiskKind.NoFuelOnTheRoute, 1),
                (VehicleRiskKind.IncompatibleStation, 1),
                (VehicleRiskKind.FuelStopCantKeepUp, 0),
                (VehicleRiskKind.WaitCycleAtIntersections, 0),
                (VehicleRiskKind.StationOnThroughPath, 0),
            ],
            report.Kinds.Select(kind => (kind.Kind, kind.Count)));
        Assert.Null(report.NotCheckedBecause);
    }

    [Fact]
    public void A_station_another_vehicle_drives_past_without_stopping_is_on_a_through_path()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(PastTheDepot().Vehicle("docker", "b", "c").Vehicle("passer", "a", "c")));

        Assert.Equal(
            (VehicleRiskKind.StationOnThroughPath, Id("depot"), Id("b"), new PointInMetres(3, 4, 0)),
            (risk.Kind, risk.SitsAt, risk.Stop, risk.Place));
        Assert.Equal([Id("docker"), Id("passer")], risk.Vehicles);
        Assert.Equal([Id("docker")], risk.Docking);
        Assert.Equal([Id("passer")], risk.HeldUp);
    }

    [Fact]
    public void A_station_on_a_through_path_is_one_risk_of_every_vehicle_that_docks_there_or_is_held_up()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(PastTheDepot()
            .Vehicle("docker 1", "b", "c").Vehicle("docker 2", "b", "a").Vehicle("passer 1", "a", "c").Vehicle("passer 2", "a", "c")));

        Assert.Equal([Id("docker 1"), Id("docker 2"), Id("passer 1"), Id("passer 2")], risk.Vehicles);
        Assert.Equal([Id("passer 1"), Id("passer 2")], risk.HeldUp);
    }

    [Fact]
    public void Two_vehicles_that_each_dock_at_a_station_and_drive_past_it_hold_each_other_up()
    {
        VehicleRisk risk = Assert.Single(RisksBesidesFuelOf(new VehiclePathLayoutBuilder()
            .Line("a", "b", "c", "a")
            .Station("depot", "b", 3, 4)
            .Vehicle("one", "b", "a", "c")
            .Vehicle("other", "b", "a", "c")));

        Assert.Equal([Id("one"), Id("other")], risk.Docking);
        Assert.Equal([Id("one"), Id("other")], risk.HeldUp);
    }

    [Fact]
    public void A_vehicle_that_drives_past_its_own_stop_isnt_held_up_by_itself()
    {
        Assert.Empty(RisksBesidesFuelOf(PastTheDepot().Vehicle("hauler", "b", "a", "c")));
    }

    [Fact]
    public void A_station_no_vehicle_docks_at_holds_nobody_up()
    {
        Assert.Empty(RisksBesidesFuelOf(PastTheDepot().Vehicle("passer", "a", "c")));
    }

    [Fact]
    public void An_unpredictable_leg_passes_no_station()
    {
        Assert.Empty(RisksBesidesFuelOf(new VehiclePathLayoutBuilder()
            .Path("in left", "a", "b", 10)
            .Path("in right", "a", "b", 10)
            .Path("on", "b", "c", 10)
            .Path("back", "c", "a", 10)
            .Station("depot", "b")
            .Vehicle("docker", "b", "c")
            .Vehicle("passer", "a", "c")));
    }

    [Fact]
    public void A_vehicle_with_an_unpredictable_leg_to_a_station_holds_nobody_up_there()
    {
        Assert.Empty(RisksBesidesFuelOf(new VehiclePathLayoutBuilder()
            .Path("in left", "a", "b", 10)
            .Path("in right", "a", "b", 10)
            .Path("out", "b", "a", 10)
            .Path("on in", "c", "b", 10)
            .Path("on", "b", "d", 10)
            .Path("home", "d", "c", 10)
            .Station("depot", "b")
            .Vehicle("docker", "a", "b")
            .Vehicle("passer", "c", "d")));
    }

    private static VehiclePathLayoutBuilder OutAndBack(bool? atA, bool? atB) =>
        new VehiclePathLayoutBuilder().Line("a", "b", "a").Station("from", "a", 3, 4, canRefuel: atA).Station("to", "b", canRefuel: atB);

    private static VehiclePathLayoutBuilder PastTheDepot() => new VehiclePathLayoutBuilder().Line("a", "b", "c", "a").Station("depot", "b", 3, 4);
}
