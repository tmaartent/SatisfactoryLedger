using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Domain.Tests.VehiclePaths.VehiclePathLayoutBuilder;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class VehiclePathConditionTests
{
    private static VehiclePathLayoutBuilder RingWithACrossing() => new VehiclePathLayoutBuilder()
        .Line("a", "b", "c", "a").Line("x", "y", "x").Overlap("a→b", 0, "x→y", 0);

    private static VehiclePathCondition ConditionOf(string path, VehiclePathLayoutBuilder paths)
    {
        VehiclePathLayout layout = paths.Build();
        return layout.ConditionOf(Assert.Single(layout.Paths, candidate => candidate.Id == Id(path)));
    }

    [Fact]
    public void A_path_joined_at_both_ends_that_crosses_nothing_is_connected()
    {
        Assert.Equal(VehiclePathCondition.Connected, ConditionOf("b→c", RingWithACrossing()));
    }

    [Theory]
    [InlineData("a→b")]
    [InlineData("x→y")]
    public void Both_paths_of_an_intersection_are_intersecting(string path)
    {
        Assert.Equal(VehiclePathCondition.Intersecting, ConditionOf(path, RingWithACrossing()));
    }

    [Theory]
    [InlineData("a→b")]
    [InlineData("c→d")]
    public void A_path_with_nothing_else_at_one_of_its_nodes_has_a_loose_end(string path)
    {
        Assert.Equal(VehiclePathCondition.LooseEnd, ConditionOf(path, new VehiclePathLayoutBuilder().Line("a", "b", "c", "d")));
    }

    [Fact]
    public void A_truck_station_at_a_paths_node_joins_that_end()
    {
        Assert.Equal(VehiclePathCondition.Connected, ConditionOf("a→b", new VehiclePathLayoutBuilder().Line("a", "b", "c").Station("ore", "a")));
    }

    [Fact]
    public void A_loose_end_goes_before_an_intersection()
    {
        VehiclePathLayoutBuilder paths = new VehiclePathLayoutBuilder().Line("a", "b").Line("x", "y", "x").Overlap("a→b", 0, "x→y", 0);

        Assert.Equal(VehiclePathCondition.LooseEnd, ConditionOf("a→b", paths));
    }

    [Fact]
    public void A_path_one_vehicle_type_it_is_meant_for_cannot_drive_is_invalid_whatever_else_holds()
    {
        VehiclePathLayoutBuilder paths = new VehiclePathLayoutBuilder()
            .Path("a→b", "a", "b", 40).Line("x", "y", "x").Overlap("a→b", 0, "x→y", 0).Judge("a→b", VehicleType.Explorer, "TooSteep");

        Assert.Equal(VehiclePathCondition.Invalid, ConditionOf("a→b", paths));
    }
}
