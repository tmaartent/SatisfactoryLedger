using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Domain.Tests.VehiclePaths.VehiclePathLayoutBuilder;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class IntersectionGroupTests
{
    private static VehiclePathLayoutBuilder Crossings() => new VehiclePathLayoutBuilder()
        .Path("north", "n1", "n2").Path("east", "e1", "e2").Path("south", "s1", "s2").Path("west", "w1", "w2");

    [Fact]
    public void Two_paths_whose_blocks_overlap_form_an_intersection_group()
    {
        VehiclePathLayout layout = Crossings().Overlap("north", 1, "east", 0).Build();

        IntersectionGroup group = Assert.Single(layout.IntersectionGroups);

        Assert.Equal([new PathBlock(Id("east"), 0), new PathBlock(Id("north"), 1)], group.Blocks);
    }

    [Fact]
    public void Crossings_that_share_a_block_chain_into_one_group()
    {
        VehiclePathLayout layout = Crossings().Overlap("north", 0, "east", 0).Overlap("north", 0, "south", 0).Overlap("south", 0, "west", 0).Build();

        IntersectionGroup group = Assert.Single(layout.IntersectionGroups);

        Assert.Equal(["east", "north", "south", "west"], group.Paths.Select(path => path.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Crossings_on_different_blocks_of_a_path_are_groups_of_their_own()
    {
        VehiclePathLayout layout = Crossings().Overlap("north", 0, "east", 0).Overlap("north", 1, "west", 0).Build();

        Assert.Equal(2, layout.IntersectionGroups.Count);
    }

    [Fact]
    public void An_overlap_both_paths_save_is_one_intersection()
    {
        VehiclePathLayout layout = Crossings().Overlap("north", 0, "east", 0).Overlap("east", 0, "north", 0).Build();

        Assert.Equal(2, Assert.Single(layout.IntersectionGroups).Blocks.Count);
    }

    [Fact]
    public void A_legacy_path_takes_no_part_in_intersections()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Path("new", "a", "b").Path("old", "c", "d", legacy: true).Overlap("new", 0, "old", 0).Build();

        Assert.Empty(layout.IntersectionGroups);
    }
}
