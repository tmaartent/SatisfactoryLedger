using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A32")]
public class NearestTruckStationTests
{
    private static VehiclePathLayoutBuilder ADeadEndAtTheOrigin() =>
        new VehiclePathLayoutBuilder().Line("a", "b", "a").Line("b", "stop").Node("a", 0, 30).Node("b", 0, 60).Node("stop", 0, 0);

    private static VehiclePathDesignRisk TheDeadEnd(VehiclePathLayoutBuilder layout) =>
        Assert.Single(VehiclePathDesignRisks.Find(layout.Build()).Risks, risk => risk.Kind == VehiclePathDesignRiskKind.DeadEnd);

    [Fact]
    public void A_vehicle_path_design_risk_names_the_closest_truck_station_on_its_network_in_a_straight_line_in_3D()
    {
        VehiclePathLayoutBuilder layout = ADeadEndAtTheOrigin()
            .Station("Up High", "a", x: 0, y: 30, z: 40)
            .Station("Low", "b", x: 0, y: 40);

        Assert.Equal(new NearestStation("Low", 40), TheDeadEnd(layout).NearestStation);
    }

    [Fact]
    public void A_truck_station_on_another_network_is_never_named_even_when_it_lies_closer()
    {
        VehiclePathLayoutBuilder layout = ADeadEndAtTheOrigin()
            .Line("x", "y", "x").Node("x", 1, 0).Node("y", 2, 0)
            .Station("Own", "a", x: 0, y: 300)
            .Station("Other", "x", x: 1, y: 0);

        Assert.Equal("Own", TheDeadEnd(layout).NearestStation?.Name);
    }

    [Fact]
    public void A_risk_on_a_network_with_no_truck_station_has_no_nearest_station()
    {
        VehiclePathLayoutBuilder layout = ADeadEndAtTheOrigin()
            .Line("x", "y", "x").Node("x", 1, 0).Node("y", 2, 0)
            .Station("Other", "x", x: 1, y: 0);

        Assert.Null(TheDeadEnd(layout).NearestStation);
    }

    [Fact]
    public void A_station_off_the_paths_is_not_its_own_nearest_station()
    {
        VehiclePathLayoutBuilder layout = new VehiclePathLayoutBuilder()
            .Line("a", "b", "a").Node("a", 0, 0).Node("b", 10, 0)
            .Station("On the paths", "a", x: 0, y: 0)
            .Station("Lonely", "nowhere", x: 5, y: 5);

        VehiclePathDesignRisk risk = Assert.Single(VehiclePathDesignRisks.Find(layout.Build()).Risks);

        Assert.Equal((VehiclePathDesignRiskKind.StationOffThePaths, "Lonely", null), (risk.Kind, risk.Station, risk.NearestStation));
    }
}
