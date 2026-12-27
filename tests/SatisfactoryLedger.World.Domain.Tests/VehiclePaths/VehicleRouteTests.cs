using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class VehicleRouteTests
{
    private static string[][] PathsPerLeg(VehicleRoute route) =>
        [.. route.Legs.Select(leg => leg.Paths.Select(path => path.Id.Id).ToArray())];

    private static VehicleRoute RouteOf(VehiclePathLayout layout, string vehicle) =>
        layout.RouteOf(Assert.Single(layout.Vehicles, candidate => candidate.Name == vehicle));

    [Fact]
    public void Each_leg_takes_the_shorter_way_by_virtual_length()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("long", "a", "b", 10.00002)
            .Path("short", "a", "b", 10.00001)
            .Path("back", "b", "a", 10)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Equal([["short"], ["back"]], PathsPerLeg(RouteOf(layout, "hauler")));
    }

    [Fact]
    public void Each_leg_runs_from_a_stop_to_the_next_and_the_last_back_to_the_first_also_when_no_way_leads_there()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Path("a→b", "a", "b", 10).Vehicle("hauler", "a", "b").Build();

        Assert.Equal(
            [("a", "b", null), ("b", "a", VehicleLegProblem.NoWay)],
            RouteOf(layout, "hauler").Legs.Select(leg => (leg.From.Id, leg.To.Id, leg.Problem)));
    }

    [Fact]
    public void A_way_of_several_paths_beats_one_path_longer_than_them_together()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("detour", "a", "c", 30)
            .Path("a→b", "a", "b", 10)
            .Path("b→c", "b", "c", 10)
            .Path("back", "c", "a", 10)
            .Vehicle("hauler", "a", "c")
            .Build();

        Assert.Equal([["a→b", "b→c"], ["back"]], PathsPerLeg(RouteOf(layout, "hauler")));
    }

    [Fact]
    public void The_last_stop_leads_back_to_the_first()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 10)
            .Path("b→c", "b", "c", 10)
            .Path("c→a", "c", "a", 10)
            .Vehicle("hauler", "a", "b", "c")
            .Build();

        Assert.Equal([["a→b"], ["b→c"], ["c→a"]], PathsPerLeg(RouteOf(layout, "hauler")));
    }

    [Fact]
    public void An_exact_tie_between_two_ways_leaves_the_leg_unpredictable()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("left", "a", "b", 10)
            .Path("right", "a", "b", 10)
            .Path("back", "b", "a", 10)
            .Vehicle("hauler", "a", "b")
            .Build();

        VehicleLeg leg = RouteOf(layout, "hauler").Legs[0];

        Assert.Equal((VehicleLegProblem.Tie, 0), (leg.Problem, leg.Paths.Count));
    }

    [Fact]
    public void A_tie_further_back_on_the_way_leaves_the_leg_unpredictable_too()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("left", "a", "b", 5)
            .Path("right", "a", "b", 5)
            .Path("b→c", "b", "c", 5)
            .Path("back", "c", "a", 10)
            .Vehicle("hauler", "a", "c")
            .Build();

        Assert.Equal(VehicleLegProblem.Tie, RouteOf(layout, "hauler").Legs[0].Problem);
    }

    [Fact]
    public void A_leg_with_no_way_between_its_stops_says_so()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 10)
            .Vehicle("hauler", "a", "b")
            .Build();

        VehicleRoute route = RouteOf(layout, "hauler");

        Assert.Equal([null, VehicleLegProblem.NoWay], route.Legs.Select(leg => leg.Problem));
    }

    [Fact]
    public void A_vehicle_drives_only_the_paths_whose_type_takes_it()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("tractor lane", "a", "b", 5, VehiclePathType.Tractor)
            .Path("truck lane", "a", "b", 10, VehiclePathType.Truck)
            .Path("back", "b", "a", 10)
            .Vehicle("tanker", VehicleType.FluidTruck, "a", "b")
            .Vehicle("tractor", VehicleType.Tractor, "a", "b")
            .Build();

        Assert.Equal([["truck lane"], ["back"]], PathsPerLeg(RouteOf(layout, "tanker")));
        Assert.Equal([["tractor lane"], ["back"]], PathsPerLeg(RouteOf(layout, "tractor")));
    }

    [Fact]
    public void A_factory_cart_drives_only_its_own_paths()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 10)
            .Path("back", "b", "a", 10)
            .Vehicle("cart", VehicleType.FactoryCart, "a", "b")
            .Build();

        Assert.All(RouteOf(layout, "cart").Legs, leg => Assert.Equal(VehicleLegProblem.NoWay, leg.Problem));
    }

    [Fact]
    public void The_route_length_is_the_virtual_length_of_every_leg_together()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 12.5)
            .Path("b→a", "b", "a", 20.25)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Equal(32.75, RouteOf(layout, "hauler").LengthMetres);
    }

    [Fact]
    public void A_route_with_a_leg_without_a_way_has_no_length()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 12.5)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Null(RouteOf(layout, "hauler").LengthMetres);
    }

    [Fact]
    public void A_vehicle_with_fewer_than_two_stops_has_no_legs()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 12.5)
            .Vehicle("hauler", "a")
            .Build();

        Assert.Empty(RouteOf(layout, "hauler").Legs);
    }
}
