using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Domain.Tests.VehiclePaths.VehiclePathLayoutBuilder;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A30")]
public class VehicleRisksTests
{
    private static IReadOnlyList<VehicleRisk> RisksOf(VehiclePathLayoutBuilder layout) => VehicleRisks.Find(layout.Build()).Risks;

    [Fact]
    public void A_vehicle_with_one_stop_has_not_enough_stations()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Station("depot", "a", 3, 4).Vehicle("hauler", "a")));

        Assert.Equal((VehicleRiskKind.NotEnoughStations, Id("depot"), Id("a")), (risk.Kind, risk.SitsAt, risk.Stop));
        Assert.Equal([Id("hauler")], risk.Vehicles);
        Assert.Equal(new PointInMetres(3, 4, 0), risk.Place);
        Assert.Equal([new DesignRiskNumber("stop", Count: 1)], risk.Numbers);
    }

    [Fact]
    public void A_vehicle_without_stops_has_not_enough_stations_and_no_place()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Vehicle("hauler")));

        Assert.Equal((VehicleRiskKind.NotEnoughStations, Id("hauler"), null, null), (risk.Kind, risk.SitsAt, risk.Stop, risk.Place));
        Assert.Equal([new DesignRiskNumber("stops", Count: 0)], risk.Numbers);
    }

    [Fact]
    public void A_stop_no_path_leads_to_from_the_one_before_is_unreachable()
    {
        VehicleRisk risk = Assert.Single(RisksOf(
            new VehiclePathLayoutBuilder().Line("b", "a").Station("from", "a").Station("to", "b", 7, 8).Vehicle("hauler", "a", "b")));

        Assert.Equal((VehicleRiskKind.StationUnreachable, Id("to"), Id("a"), Id("b")), (risk.Kind, risk.SitsAt, risk.From, risk.Stop));
        Assert.Equal([Id("hauler")], risk.Vehicles);
        Assert.Equal(new PointInMetres(7, 8, 0), risk.Place);
    }

    [Fact]
    public void The_first_stop_is_unreachable_when_nothing_leads_back_to_it()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "c").Vehicle("hauler", "a", "b", "c")));

        Assert.Equal((VehicleRiskKind.StationUnreachable, Id("c"), Id("a")), (risk.Kind, risk.From, risk.Stop));
    }

    [Fact]
    public void A_stop_is_unreachable_over_paths_that_dont_take_the_vehicle()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder()
            .Path("out", "a", "b", 10)
            .Path("back", "b", "a", 10, VehiclePathType.Explorer)
            .Vehicle("hauler", VehicleType.Truck, "a", "b")
            .Vehicle("scout", VehicleType.Explorer, "a", "b")));

        Assert.Equal([Id("hauler")], risk.Vehicles);
    }

    [Fact]
    public void A_leg_that_two_vehicles_cant_drive_is_one_risk_of_both()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b").Vehicle("first", "a", "b").Vehicle("second", "b", "a")));

        Assert.Equal([Id("first"), Id("second")], risk.Vehicles);
    }

    [Fact]
    public void An_unreachable_stop_without_a_truck_station_sits_at_its_path_node()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("b", "a").Node("a", 0, 0).Node("b", 5, 6).Vehicle("hauler", "a", "b")));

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
        Assert.Empty(VehicleRisks.Find(layout).Risks);
    }

    [Theory]
    [InlineData(VehicleType.FluidTruck, false)]
    [InlineData(VehicleType.Truck, true)]
    [InlineData(VehicleType.Tractor, true)]
    public void A_stop_at_a_truck_station_of_the_other_form_is_incompatible(VehicleType vehicle, bool fluidStation)
    {
        VehicleRisk risk = Assert.Single(
            RisksOf(new VehiclePathLayoutBuilder()
                .Line("a", "b", "a")
                .Station("same", "a", fluid: !fluidStation)
                .Station("other", "b", 7, 8, fluidStation)
                .Vehicle("hauler", vehicle, "a", "b")),
            risk => risk.Kind == VehicleRiskKind.IncompatibleStation);

        Assert.Equal((Id("other"), Id("b"), fluidStation), (risk.SitsAt, risk.Stop, risk.FluidStation));
        Assert.Equal(new PointInMetres(7, 8, 0), risk.Place);
    }

    [Fact]
    public void An_incompatible_station_is_one_risk_of_every_vehicle_of_the_other_form_that_stops_there()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder()
            .Line("a", "b", "a")
            .Station("gas", "a", fluid: true)
            .Vehicle("first", "a", "b", "a", "b")
            .Vehicle("second", "b", "a")));

        Assert.Equal([Id("first"), Id("second")], risk.Vehicles);
    }

    [Fact]
    public void A_round_trip_between_stations_of_its_own_form_has_no_risks()
    {
        Assert.Empty(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Station("from", "a").Station("to", "b").Vehicle("hauler", "a", "b")));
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
                (VehicleRiskKind.IncompatibleStation, 1),
                (VehicleRiskKind.WaitCycleAtIntersections, 0),
                (VehicleRiskKind.StationOnThroughPath, 0),
            ],
            report.Kinds.Select(kind => (kind.Kind, kind.Count)));
        Assert.Null(report.NotCheckedBecause);
    }

    [Fact]
    public void A_station_another_vehicle_drives_past_without_stopping_is_on_a_through_path()
    {
        VehicleRisk risk = Assert.Single(RisksOf(PastTheDepot().Vehicle("docker", "b", "c").Vehicle("passer", "a", "c")));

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
        VehicleRisk risk = Assert.Single(RisksOf(PastTheDepot()
            .Vehicle("docker 1", "b", "c").Vehicle("docker 2", "b", "a").Vehicle("passer 1", "a", "c").Vehicle("passer 2", "a", "c")));

        Assert.Equal([Id("docker 1"), Id("docker 2"), Id("passer 1"), Id("passer 2")], risk.Vehicles);
        Assert.Equal([Id("passer 1"), Id("passer 2")], risk.HeldUp);
    }

    [Fact]
    public void Two_vehicles_that_each_dock_at_a_station_and_drive_past_it_hold_each_other_up()
    {
        VehicleRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder()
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
        Assert.Empty(RisksOf(PastTheDepot().Vehicle("hauler", "b", "a", "c")));
    }

    [Fact]
    public void A_station_no_vehicle_docks_at_holds_nobody_up()
    {
        Assert.Empty(RisksOf(PastTheDepot().Vehicle("passer", "a", "c")));
    }

    [Fact]
    public void An_unpredictable_leg_passes_no_station()
    {
        Assert.Empty(RisksOf(new VehiclePathLayoutBuilder()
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
        Assert.Empty(RisksOf(new VehiclePathLayoutBuilder()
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

    private static VehiclePathLayoutBuilder PastTheDepot() => new VehiclePathLayoutBuilder().Line("a", "b", "c", "a").Station("depot", "b", 3, 4);
}
