using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

public class TruckTestWorldRouteTests
{
    private static string Number(VehiclePath path) => path.Id.Id[(path.Id.Id.LastIndexOf('_') + 1)..];

    private static Vehicle StoppingAtOnlyExplorer(VehicleType type)
    {
        TruckStation onlyExplorer = Assert.Single(Layout.Stations, station => station.Name == "Only explorer");
        return Assert.Single(Layout.Vehicles, vehicle => vehicle.Type == type && vehicle.Stops.Contains(onlyExplorer.DockingNode));
    }

    [Fact]
    public void R1_takes_the_shorter_way_uphill_rather_than_the_flat_way_round()
    {
        VehicleLeg leg = Layout.RouteOf(Vehicle("R1")).Legs[0];

        Assert.Contains("2146933374", leg.Paths.Select(Number));
        Assert.Equal(151.6, Math.Round(leg.LengthMetres, 1));
    }

    [Fact]
    public void R2_takes_the_left_lane_3_8_mm_shorter_than_the_right()
    {
        string[] way = [.. Layout.RouteOf(Vehicle("r2")).Legs[0].Paths.Select(Number)];

        Assert.Superset(new HashSet<string> { "2147370974", "2147373369", "2147368428" }, way.ToHashSet());
        Assert.DoesNotContain(way, number => number is "2147369265" or "2147372578" or "2147367814");
    }

    [Fact]
    public void The_truck_of_T3_and_T4_has_no_way_back_from_the_station_only_explorer_paths_leave()
    {
        VehicleRoute route = Layout.RouteOf(StoppingAtOnlyExplorer(VehicleType.Truck));

        Assert.Equal([null, null, VehicleLegProblem.NoWay], route.Legs.Select(leg => leg.Problem));
        Assert.Null(route.LengthMetres);
    }

    [Fact]
    public void The_explorer_of_T3_drives_to_the_station_only_explorer_paths_reach_and_back()
    {
        Assert.All(Layout.RouteOf(StoppingAtOnlyExplorer(VehicleType.Explorer)).Legs, leg => Assert.Null(leg.Problem));
    }

    [Fact]
    public void E2s_truck_has_no_way_back_over_its_one_way_path()
    {
        TruckStation wrongIn = Assert.Single(Layout.Stations, station => station.Name == "E2 Wrong In");
        Vehicle truck = Assert.Single(Layout.Vehicles, vehicle => vehicle.Stops.Contains(wrongIn.DockingNode));

        Assert.Equal([null, VehicleLegProblem.NoWay], Layout.RouteOf(truck).Legs.Select(leg => leg.Problem));
    }

    [Fact]
    public void No_leg_in_the_Truck_Test_World_is_an_exact_tie()
    {
        Assert.DoesNotContain(Layout.Vehicles.SelectMany(vehicle => Layout.RouteOf(vehicle).Legs), leg => leg.Problem == VehicleLegProblem.Tie);
    }
}
