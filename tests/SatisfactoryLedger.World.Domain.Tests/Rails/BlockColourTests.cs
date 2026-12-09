using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class BlockColourTests
{
    private const int Palette = 8;

    private static int ColourOf(RailLayout layout, string track) =>
        layout.BlockColours(Palette)[layout.Networks.SelectMany(network => network.Blocks).Single(block => block.Tracks.Any(candidate => candidate.Id.Id == track))];

    [Fact]
    public void Blocks_that_meet_at_a_signal_have_different_colours()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .Signal("s", SignalKind.Block, guarded: "a", observed: "b")
            .Build();

        Assert.NotEqual(ColourOf(layout, "a"), ColourOf(layout, "b"));
    }

    [Fact]
    public void Every_block_meeting_a_junction_s_block_has_another_colour_than_it()
    {
        RailLayout layout = new RailLayoutBuilder().Track("in").Track("main").Track("left").Track("right")
            .Join("in", 1, "main", 0).Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Signal("entry", SignalKind.Path, guarded: "in", observed: "main")
            .Signal("to left", SignalKind.Block, guarded: "main", observed: "left")
            .Signal("to right", SignalKind.Block, guarded: "main", observed: "right")
            .Build();

        int[] around = [ColourOf(layout, "in"), ColourOf(layout, "left"), ColourOf(layout, "right")];

        Assert.DoesNotContain(ColourOf(layout, "main"), around);
    }

    [Fact]
    public void A_colour_comes_back_once_the_blocks_no_longer_meet()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c")
            .Signal("s1", SignalKind.Block, guarded: "a", observed: "b")
            .Signal("s2", SignalKind.Block, guarded: "b", observed: "c")
            .Build();

        Assert.Equal((0, 1, 0), (ColourOf(layout, "a"), ColourOf(layout, "b"), ColourOf(layout, "c")));
    }
}
