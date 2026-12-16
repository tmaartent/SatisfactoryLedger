using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class RunOfTrackTests
{
    private static string[][] RunsOf(RailLayout layout) =>
        [.. layout.Runs.Select(run => run.Tracks.Select(track => track.Id.Id).Order(StringComparer.Ordinal).ToArray())];

    private static Track TrackOf(RailLayout layout, string id) => layout.Tracks.Single(track => track.Id.Id == id);

    [Fact]
    public void Track_without_switches_is_one_run()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c").Build();

        Assert.Equal([["a", "b", "c"]], RunsOf(layout));
    }

    [Fact]
    public void A_signal_does_not_split_a_run()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .Signal("s", SignalKind.Block, guarded: "a", observed: "b")
            .Build();

        Assert.Equal([["a", "b"]], RunsOf(layout));
    }

    [Fact]
    public void A_switch_ends_the_run_on_each_of_its_branches()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Build();

        Assert.Equal([["main"], ["left"], ["right"]], RunsOf(layout));
    }

    [Fact]
    public void Each_track_answers_the_run_it_lies_on()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Track("d")
            .Line("a", "b").Join("b", 1, "c", 0).Join("b", 1, "d", 0)
            .Build();

        Assert.Same(layout.RunOf(TrackOf(layout, "a")), layout.RunOf(TrackOf(layout, "b")));
        Assert.NotSame(layout.RunOf(TrackOf(layout, "b")), layout.RunOf(TrackOf(layout, "c")));
    }

    [Fact]
    public void A_pair_of_signals_facing_each_other_is_a_point_signalled_both_ways()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .Signal("east", SignalKind.Block, guarded: "a", observed: "b")
            .Signal("west", SignalKind.Block, guarded: "b", observed: "a")
            .Build();

        SignalPoint point = Assert.Single(Assert.Single(layout.Runs).Points);

        Assert.True(point.BothWays);
        Assert.Equal(["east", "west"], point.Signals.Select(signal => signal.Signal.Id.Id));
    }

    [Fact]
    public void A_lone_signal_is_a_point_signalled_one_way()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .Signal("east", SignalKind.Block, guarded: "a", observed: "b")
            .Build();

        Assert.False(Assert.Single(Assert.Single(layout.Runs).Points).BothWays);
    }

    [Fact]
    public void A_signal_at_a_switch_is_on_no_run()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Signal("s", SignalKind.Path, guarded: "main", observed: "left")
            .Build();

        Assert.All(layout.Runs, run => Assert.Empty(run.Points));
    }
}
