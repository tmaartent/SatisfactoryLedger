using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Domain.Tests.VehiclePaths.VehiclePathLayoutBuilder;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A29")]
public class VehiclePathDesignRisksTests
{
    private static IReadOnlyList<VehiclePathDesignRisk> RisksOf(VehiclePathLayoutBuilder layout) => VehiclePathDesignRisks.Find(layout.Build()).Risks;

    [Fact]
    public void A_node_that_paths_only_arrive_at_is_a_dead_end()
    {
        VehiclePathDesignRisk risk = Assert.Single(RisksOf(
            new VehiclePathLayoutBuilder().Line("a", "b", "a").Line("b", "stop").Node("a", 0, 0).Node("b", 10, 0).Node("stop", 20, 5)));

        Assert.Equal((VehiclePathDesignRiskKind.DeadEnd, Id("stop"), DeadEndWay.OnlyArrive), (risk.Kind, risk.SitsAt, risk.Way));
        Assert.Equal(new PointInMetres(20, 5, 0), risk.Place);
    }

    [Fact]
    public void A_node_that_paths_only_leave_is_a_dead_end()
    {
        VehiclePathDesignRisk risk = Assert.Single(RisksOf(
            new VehiclePathLayoutBuilder().Line("a", "b", "a").Line("start", "b").Node("a", 0, 0).Node("b", 10, 0).Node("start", 20, 5)));

        Assert.Equal((VehiclePathDesignRiskKind.DeadEnd, Id("start"), DeadEndWay.OnlyLeave), (risk.Kind, risk.SitsAt, risk.Way));
        Assert.Equal(new PointInMetres(20, 5, 0), risk.Place);
    }

    [Fact]
    public void A_dead_end_that_several_paths_arrive_at_is_one_risk_with_all_of_them()
    {
        VehiclePathDesignRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Line("a", "stop").Line("b", "stop")));

        Assert.Equal([Id("a→stop"), Id("b→stop")], risk.Paths);
    }

    [Fact]
    public void A_node_with_a_truck_station_that_paths_only_arrive_at_is_a_dead_end_too()
    {
        VehiclePathDesignRisk risk = Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "a").Line("b", "dock").Station("depot", "dock")));

        Assert.Equal((VehiclePathDesignRiskKind.DeadEnd, Id("dock")), (risk.Kind, risk.SitsAt));
    }

    [Fact]
    public void A_round_trip_has_no_risks()
    {
        Assert.Empty(RisksOf(new VehiclePathLayoutBuilder().Line("a", "b", "c", "a").Station("depot", "a")));
    }

    [Fact]
    public void A_truck_station_whose_docking_node_joins_no_path_is_off_the_paths()
    {
        VehiclePathDesignRisk risk = Assert.Single(RisksOf(
            new VehiclePathLayoutBuilder().Line("a", "b", "a").Node("a", 0, 0).Node("b", 30, 0).Station("depot", "lone", 33, 4)));

        Assert.Equal((VehiclePathDesignRiskKind.StationOffThePaths, Id("depot"), "depot"), (risk.Kind, risk.SitsAt, risk.Station));
        Assert.Equal(new PointInMetres(33, 4, 0), risk.Place);
        Assert.Equal([new DesignRiskNumber("nearest path node", Metres: 5)], risk.Numbers);
        Assert.Empty(risk.Paths);
    }

    [Fact]
    public void A_truck_station_in_a_world_without_paths_is_off_them_with_no_distance()
    {
        Assert.Empty(Assert.Single(RisksOf(new VehiclePathLayoutBuilder().Station("depot", "lone"))).Numbers);
    }

    [Fact]
    public void Risks_on_a_network_no_vehicle_stops_on_are_unused_except_a_station_off_the_paths()
    {
        IReadOnlyList<VehiclePathDesignRisk> risks = RisksOf(new VehiclePathLayoutBuilder()
            .Line("a", "b", "a").Line("b", "used")
            .Line("x", "y", "x").Line("y", "unused")
            .Station("depot", "lone")
            .Vehicle("hauler", "a", "b"));

        Assert.Equal([(Id("depot"), false), (Id("unused"), true), (Id("used"), false)], risks.Select(risk => (risk.SitsAt, risk.Unused)));
    }

    [Fact]
    public void The_kinds_come_in_the_rules_order_each_with_its_count()
    {
        var report = VehiclePathDesignRisks.Find(new VehiclePathLayoutBuilder().Line("a", "b").Station("depot", "lone").Build());

        Assert.Equal(
            [(VehiclePathDesignRiskKind.StationOffThePaths, 1), (VehiclePathDesignRiskKind.DeadEnd, 2)],
            report.Kinds.Select(kind => (kind.Kind, kind.Count)));
        Assert.Null(report.NotCheckedBecause);
    }
}
