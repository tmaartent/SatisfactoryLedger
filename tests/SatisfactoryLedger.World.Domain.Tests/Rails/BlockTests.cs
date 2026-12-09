using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class BlockTests
{
    private static string[][] BlocksOf(RailLayout layout) =>
        [.. layout.Networks.SelectMany(network => network.Blocks).Select(TracksOf)];

    private static string[] TracksOf(Block block) => [.. block.Tracks.Select(track => track.Id.Id).Order(StringComparer.Ordinal)];

    private static Block BlockOf(RailLayout layout, string track) =>
        layout.Networks.SelectMany(network => network.Blocks).Single(block => block.Tracks.Any(candidate => candidate.Id.Id == track));

    [Fact]
    public void Track_without_signals_is_one_block()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c").Build();

        Assert.Equal([["a", "b", "c"]], BlocksOf(layout));
    }

    [Fact]
    public void A_block_signal_splits_the_track_into_two_blocks()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c")
            .Signal("s", SignalKind.Block, guarded: "a", observed: "b")
            .Build();

        Assert.Equal([["a"], ["b", "c"]], BlocksOf(layout));
    }

    [Fact]
    public void A_switch_inside_a_block_does_not_split_it()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Build();

        Assert.Equal([["left", "main", "right"]], BlocksOf(layout));
    }

    [Fact]
    public void A_two_way_signal_pair_splits_the_track_both_ways()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .Signal("towards b", SignalKind.Block, guarded: "a", observed: "b", twoWay: true)
            .Signal("towards a", SignalKind.Block, guarded: "b", observed: "a", twoWay: true)
            .Build();

        Assert.Equal([["a"], ["b"]], BlocksOf(layout));
    }

    [Fact]
    public void A_signal_at_a_switch_splits_only_the_branch_it_stands_on()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Signal("s", SignalKind.Block, guarded: "left", observed: "main")
            .Build();

        Assert.Equal([["left"], ["main", "right"]], BlocksOf(layout));
    }

    [Fact]
    public void A_signal_on_a_switchs_single_side_leaves_its_branches_in_one_block()
    {
        RailLayout layout = new RailLayoutBuilder().Track("in").Track("main").Track("left").Track("right")
            .Join("in", 1, "main", 0).Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Signal("s", SignalKind.Block, guarded: "in", observed: "main")
            .Build();

        Assert.Equal([["in"], ["left", "main", "right"]], BlocksOf(layout));
    }

    [Fact]
    public void A_two_way_signal_pair_at_a_switch_splits_its_branch_both_ways()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Signal("towards main", SignalKind.Block, guarded: "left", observed: "main", twoWay: true)
            .Signal("towards left", SignalKind.Block, guarded: "main", observed: "left", twoWay: true)
            .Build();

        Assert.Equal([["left"], ["main", "right"]], BlocksOf(layout));
    }

    [Fact]
    public void A_path_signal_into_a_junction_makes_a_path_block()
    {
        RailLayout layout = new RailLayoutBuilder().Track("in").Track("main").Track("left").Track("right")
            .Join("in", 1, "main", 0).Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Signal("entry", SignalKind.Path, guarded: "in", observed: "main")
            .Build();

        Assert.True(BlockOf(layout, "main").IsPathBlock);
        Assert.Equal(["left", "main", "right"], TracksOf(BlockOf(layout, "main")));
    }

    [Fact]
    public void A_block_a_block_signal_leads_into_is_no_path_block()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .Signal("s", SignalKind.Block, guarded: "a", observed: "b")
            .Build();

        Assert.False(BlockOf(layout, "b").IsPathBlock);
    }

    [Fact]
    public void Each_rail_network_has_blocks_of_its_own()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("spur").Line("a", "b").Build();

        Assert.Equal([["a", "b"]], layout.Networks[0].Blocks.Select(TracksOf));
        Assert.Equal([["spur"]], layout.Networks[1].Blocks.Select(TracksOf));
    }
}
