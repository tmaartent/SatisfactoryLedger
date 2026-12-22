using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

public class TruckTestWorldVehiclePathsTests
{
    [Fact]
    public void The_crossings_of_B2_close_together_form_one_intersection_group()
    {
        IntersectionGroup group = Assert.Single(Layout.IntersectionGroups, group => group.Paths.Contains(Path("2147102514")));

        Assert.Equal(
            new HashSet<string> { "2147102514", "2147104243", "2147098217", "2147103200" },
            group.Paths.Select(path => path.Id[(path.Id.LastIndexOf('_') + 1)..]).ToHashSet());
    }

    [Fact]
    public void The_fourth_crossing_of_B2_is_an_intersection_group_of_its_own()
    {
        IntersectionGroup group = Assert.Single(Layout.IntersectionGroups, group => group.Paths.Contains(Path("2147103564")));

        Assert.Equal(new HashSet<string> { "2147103564", "2147099033" }, group.Paths.Select(path => path.Id[(path.Id.LastIndexOf('_') + 1)..]).ToHashSet());
    }

    [Theory]
    [InlineData("R1")]
    [InlineData("r2")]
    [InlineData("f1")]
    [InlineData("v1")]
    public void The_network_a_vehicle_stops_on_is_in_use(string vehicle)
    {
        Assert.False(Layout.IsUnused(NetworkOf(Vehicle(vehicle))));
    }

    [Fact]
    public void E4s_network_is_the_only_unused_one_with_paths_since_its_truck_doesnt_drive_by_itself()
    {
        VehiclePathNetwork unused = Assert.Single(Layout.Networks, network => network.Paths.Count > 0 && Layout.IsUnused(network));

        Assert.Contains(unused.Paths, path => path.Id == Path("2147095268"));
    }

    [Theory]
    [InlineData("E1 BUILT BEFORE")]
    [InlineData("Not connected station")]
    public void A_truck_station_whose_docking_node_joins_no_path_is_an_unused_network_of_its_own(string name)
    {
        VehiclePathNetwork network = Assert.Single(Layout.Networks, network => network.Stations.Any(station => station.Name == name));

        Assert.Equal((0, 1, true), (network.Paths.Count, network.Stations.Count, Layout.IsUnused(network)));
    }

    [Fact]
    public void Every_other_truck_station_sits_on_a_network_with_paths()
    {
        Assert.Equal(
            ["E1 BUILT BEFORE", "Not connected station"],
            Layout.Networks.Where(network => network.Paths.Count == 0).SelectMany(network => network.Stations).Select(station => station.Name).Order(StringComparer.Ordinal));
    }
}
