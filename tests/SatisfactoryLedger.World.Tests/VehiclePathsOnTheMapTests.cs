using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

public class VehiclePathsOnTheMapTests
{
    private static readonly WorldMapResponse Map = WorldMap.For(Document, null);

    private static MapVehiclePath OnTheMap(string number) => Assert.Single(Map.VehiclePaths, path => path.Id == Path(number).Id);

    [Fact]
    public void Every_vehicle_path_is_on_the_map_with_its_curve_in_metres()
    {
        MapVehiclePath path = OnTheMap("2147379832");

        Assert.Equal(189, Map.VehiclePaths.Count);
        Assert.Equal(64.0, Math.Round(Math.Sqrt(Math.Pow(path.Curve[^1].Location.X - path.Curve[0].Location.X, 2) + Math.Pow(path.Curve[^1].Location.Y - path.Curve[0].Location.Y, 2)), 1));
    }

    [Fact]
    public void A_vehicle_path_is_on_the_map_with_its_type_and_the_games_verdicts()
    {
        MapVehiclePath path = OnTheMap("2147379832");

        Assert.Equal(VehiclePathType.Universal, path.Type);
        Assert.Equal(
            [new PathVerdictResponse(VehicleType.Tractor, "Valid", 64.08), new PathVerdictResponse(VehicleType.Truck, "Valid", 64.00), new PathVerdictResponse(VehicleType.Explorer, "Valid", 64.03)],
            path.Verdicts);
    }

    [Fact]
    public void A_vehicle_path_in_an_intersection_is_marked_on_the_map()
    {
        Assert.Equal((true, false), (OnTheMap("2147103200").Intersection, OnTheMap("2147379832").Intersection));
    }

    [Fact]
    public void The_paths_of_an_unused_vehicle_path_network_are_marked_unused_on_the_map()
    {
        MapVehiclePath unused = OnTheMap("2147095268");

        Assert.True(unused.Unused);
        Assert.All(Map.VehiclePaths.Where(path => path.VehiclePathNetwork != unused.VehiclePathNetwork), path => Assert.False(path.Unused));
    }

    [Fact]
    public void Vehicle_paths_joined_at_their_nodes_share_a_vehicle_path_network_on_the_map()
    {
        Assert.Equal(OnTheMap("2147372890").VehiclePathNetwork, OnTheMap("2147356363").VehiclePathNetwork);
        Assert.NotEqual(OnTheMap("2147372890").VehiclePathNetwork, OnTheMap("2147095268").VehiclePathNetwork);
    }

    [Fact]
    public void No_path_of_the_Truck_Test_World_is_legacy_on_the_map()
    {
        Assert.DoesNotContain(Map.VehiclePaths, path => path.Legacy);
    }

    [Fact]
    public void A_snapshot_from_before_vehicle_paths_were_read_has_none_on_the_map()
    {
        Assert.Empty(WorldMap.For(Document with { VehiclePaths = null }, null).VehiclePaths);
    }

    [Fact]
    public void A_snapshot_of_a_world_without_vehicle_paths_has_none_on_the_map()
    {
        Assert.Empty(WorldMap.For(TestWorldSnapshot.Document, null).VehiclePaths);
    }

    [Fact]
    public void A_stored_version_17_snapshot_reads_as_one_from_before_vehicle_paths_were_read()
    {
        SnapshotDocument read = SnapshotDocument.FromJson(File.ReadAllText("Fixtures/RailTestWorldSnapshotV17.json"));

        Assert.Null(read.VehiclePaths);
    }
}
