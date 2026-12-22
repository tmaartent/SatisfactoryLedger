using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class VehiclePathNetworkTests
{
    private static string[][] PathsPerNetwork(VehiclePathLayout layout) =>
        [.. layout.Networks.Select(network => network.Paths.Select(path => path.Id.Id).Order(StringComparer.Ordinal).ToArray())];

    [Fact]
    public void Paths_joined_at_their_nodes_are_one_network()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("a", "b", "c").Path("c→a", "c", "a").Build();

        Assert.Equal([["a→b", "b→c", "c→a"]], PathsPerNetwork(layout));
    }

    [Fact]
    public void Paths_that_share_no_node_are_networks_of_their_own_the_largest_first()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("x", "y").Line("a", "b", "c").Build();

        Assert.Equal([["a→b", "b→c"], ["x→y"]], PathsPerNetwork(layout));
    }

    [Fact]
    public void A_network_no_vehicle_has_a_stop_on_is_unused()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("a", "b", "c").Line("x", "y").Vehicle("hauler", "a", "c").Build();

        Assert.Equal([false, true], layout.Networks.Select(layout.IsUnused));
    }

    [Fact]
    public void One_stop_of_a_vehicle_on_a_network_makes_it_used()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("a", "b").Vehicle("explorer", VehicleType.Explorer, "x", "b").Build();

        Assert.False(layout.IsUnused(Assert.Single(layout.Networks)));
    }

    [Fact]
    public void A_truck_station_belongs_to_the_network_its_docking_node_joins()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("a", "b").Line("x", "y").Station("depot", "y").Build();

        Assert.Equal([[], ["depot"]], layout.Networks.Select(network => network.Stations.Select(station => station.Id.Id)));
    }

    [Fact]
    public void A_truck_station_whose_docking_node_joins_no_path_is_a_network_of_its_own_after_those_with_paths()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("a", "b").Station("off the road", "lone").Build();

        Assert.Equal([["a→b"], []], PathsPerNetwork(layout));
        Assert.Equal("off the road", Assert.Single(layout.Networks[1].Stations).Id.Id);
    }

    [Fact]
    public void A_network_of_a_truck_station_alone_is_unused_when_no_vehicle_stops_there()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Station("built before", "lone").Station("visited", "other").Vehicle("explorer", "other").Build();

        Assert.Equal([true, false], layout.Networks.Select(layout.IsUnused));
    }
}
