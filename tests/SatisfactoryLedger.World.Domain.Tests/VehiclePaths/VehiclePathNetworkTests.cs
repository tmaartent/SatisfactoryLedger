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
}
