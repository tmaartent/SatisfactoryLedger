using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class SignalErrorTests
{
    [Fact]
    public void A_block_with_entry_signals_and_none_leading_out_has_no_exit_signal()
    {
        RailLayout layout = Looped(new RailLayoutBuilder().Track("west").Track("middle").Track("east").Line("west", "middle", "east")
            .Signal("s1", SignalKind.Block, "west", "middle")
            .Signal("s2", SignalKind.Block, "east", "middle"));

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal(
            (RailDesignRiskKind.NoExitSignal, RailRiskSite.Block, "s1", new PointInMetres(100, 0, 0)),
            (risk.Kind, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["middle"], risk.Tracks.Select(track => track.Id));
        Assert.Equal(["s1", "s2"], risk.SignalsInError.Select(signal => signal.Id));
    }

    [Fact]
    public void A_block_with_a_signal_leading_out_at_each_end_has_an_exit()
    {
        RailLayout layout = Looped(new RailLayoutBuilder().Track("west").Track("middle").Track("east").Line("west", "middle", "east")
            .Signal("s1", SignalKind.Block, "west", "middle", twoWay: true)
            .Signal("s2", SignalKind.Block, "east", "middle", twoWay: true)
            .Signal("s3", SignalKind.Block, "middle", "west", twoWay: true)
            .Signal("s4", SignalKind.Block, "middle", "east", twoWay: true));

        Assert.DoesNotContain(RailDesignRiskKind.NoExitSignal, RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void A_terminus_ending_at_a_buffer_stop_has_no_exit_signal()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Line("line", "stub")
            .Signal("s1", SignalKind.Block, "line", "stub")
            .BufferStop("west", "line", 0).BufferStop("east", "stub", 1)
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.NoExitSignal, "s1"), (risk.Kind, risk.SitsAt.Id));
        Assert.Equal(["stub"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void A_block_with_several_entry_signals_is_reported_once_at_its_first_entry_signal_with_the_whole_block()
    {
        RailLayout layout = Looped(new RailLayoutBuilder().Track("west").Track("m1").Track("m2").Track("east").Line("west", "m1", "m2", "east")
            .Signal("s9", SignalKind.Block, "west", "m1")
            .Signal("s2", SignalKind.Block, "east", "m2"));

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal("s2", risk.SitsAt.Id);
        Assert.Equal(["m1", "m2"], risk.Tracks.Select(track => track.Id));
        Assert.Equal(["s2", "s9"], risk.SignalsInError.Select(signal => signal.Id));
    }

    [Fact]
    public void A_loop_with_one_signal_loops_into_itself()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c").Join("c", 1, "a", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.SignalLoopsIntoItself, RailRiskSite.Block, "s1"), (risk.Kind, risk.Site, risk.SitsAt.Id));
        Assert.Equal(["a", "b", "c"], risk.Tracks.Select(track => track.Id));
        Assert.Equal(["s1"], risk.SignalsInError.Select(signal => signal.Id));
    }

    [Fact]
    public void A_loop_with_two_signals_doesnt_loop_into_itself()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c").Join("c", 1, "a", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Signal("s2", SignalKind.Block, "c", "a")
            .Build();

        Assert.Empty(RailDesignRisks.Find(layout).Risks);
    }

    [Fact]
    public void A_turning_loop_with_one_signal_loops_into_itself_since_the_signal_has_the_same_block_on_both_sides()
    {
        RailLayout layout = new RailLayoutBuilder().Track("stem").Track("left").Track("x").Track("right")
            .Join("stem", 1, "left", 0).Join("stem", 1, "right", 0).Join("left", 1, "x", 0).Join("x", 1, "right", 1)
            .Signal("s1", SignalKind.Block, "left", "x")
            .BufferStop("stop", "stem", 0)
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.SignalLoopsIntoItself, "s1"), (risk.Kind, risk.SitsAt.Id));
        Assert.Equal(["s1"], risk.SignalsInError.Select(signal => signal.Id));
    }

    [Fact]
    public void A_block_entered_by_a_block_signal_and_a_path_signal_has_mixed_entry_signals()
    {
        RailLayout layout = Junction(SignalKind.Block, SignalKind.Path);

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.MixedEntrySignals, RailRiskSite.Block, "s1"), (risk.Kind, risk.Site, risk.SitsAt.Id));
        Assert.Equal(["trunk"], risk.Tracks.Select(track => track.Id));
        Assert.Equal(["s1", "s2"], risk.SignalsInError.Select(signal => signal.Id));
        Assert.Equal([("block signals", 1), ("path signals", 1)], risk.Numbers.Select(number => (number.Name, number.Count)));
    }

    [Fact]
    public void A_block_entered_by_path_signals_only_has_no_mixed_entry_signals()
    {
        Assert.Empty(RailDesignRisks.Find(Junction(SignalKind.Path, SignalKind.Path)).Risks);
    }

    [Fact]
    public void A_path_block_holding_a_train_station_is_a_station_in_a_path_block()
    {
        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(StationBehind(SignalKind.Path)).Risks);

        Assert.Equal((RailDesignRiskKind.StationInAPathBlock, RailRiskSite.Block, "s1"), (risk.Kind, risk.Site, risk.SitsAt.Id));
        Assert.Equal(["station"], risk.Tracks.Select(track => track.Id));
        Assert.Equal(["s1"], risk.SignalsInError.Select(signal => signal.Id));
    }

    [Fact]
    public void A_block_holding_a_train_station_behind_a_block_signal_is_fine()
    {
        Assert.Empty(RailDesignRisks.Find(StationBehind(SignalKind.Block)).Risks);
    }

    [Theory]
    [InlineData("nothing")]
    [InlineData("a removed track")]
    public void A_signal_that_observes_no_track_end_is_a_signal_on_no_track(string observes)
    {
        TrackEnd[] observed = observes == "nothing" ? [] : [new TrackEnd(BuildableId.Of("removed"), 0)];
        RailLayout layout = new RailLayoutBuilder().Track("a").BufferStop("stop", "a", 0)
            .Signal("lost", SignalKind.Block, [new TrackEnd(BuildableId.Of("a"), 1)], observed)
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.SignalOnNoTrack);

        Assert.Equal((RailRiskSite.Signal, "lost", new PointInMetres(100, 0, 0)), (risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["a"], risk.Tracks.Select(track => track.Id));
        Assert.Equal(["lost"], risk.SignalsInError.Select(signal => signal.Id));
    }

    [Fact]
    public void A_signal_that_guards_no_track_end_is_a_signal_on_no_track()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").BufferStop("stop", "a", 1)
            .Signal("lost", SignalKind.Block, [], [new TrackEnd(BuildableId.Of("a"), 0)])
            .Build();

        Assert.Contains(RailDesignRiskKind.SignalOnNoTrack, RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void A_signal_whose_every_end_is_on_no_known_track_is_a_signal_on_no_track_with_no_place()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").BufferStop("west", "a", 0).BufferStop("east", "a", 1)
            .Signal("lost", SignalKind.Block, [new TrackEnd(BuildableId.Of("removed"), 1)], [new TrackEnd(BuildableId.Of("also removed"), 0)])
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.SignalOnNoTrack, RailRiskSite.Signal, "lost"), (risk.Kind, risk.Site, risk.SitsAt.Id));
        Assert.Null(risk.Place);
        Assert.Empty(risk.Tracks);
        Assert.False(risk.Unused);
    }

    [Fact]
    public void A_signal_on_no_known_track_sits_where_it_stands()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").BufferStop("west", "a", 0).BufferStop("east", "a", 1)
            .Signal("lost", SignalKind.Block, [], [], standsAt: new PointInMetres(300, -20, 5))
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.SignalOnNoTrack, new PointInMetres(300, -20, 5)), (risk.Kind, risk.Place));
    }

    private static RailLayout Junction(SignalKind left, SignalKind right) => new RailLayoutBuilder()
        .Track("left").Track("right").Track("trunk").Track("beyond")
        .Join("left", 1, "trunk", 0).Join("right", 1, "trunk", 0).Line("trunk", "beyond")
        .Signal("s1", left, "left", "trunk")
        .Signal("s2", right, "right", "trunk")
        .Signal("s3", SignalKind.Block, "trunk", "beyond")
        .Join("beyond", 1, "left", 0).BufferStop("right stop", "right", 0)
        .Build();

    private static RailLayout StationBehind(SignalKind kind) => Looped(new RailLayoutBuilder()
        .Track("west").Track("station").Track("east").Line("west", "station", "east")
        .Signal("s1", kind, "west", "station")
        .Signal("s2", SignalKind.Block, "station", "east")
        .Station("Copper Hill", "station"));

    private static RailLayout Looped(RailLayoutBuilder builder) =>
        builder.Join("east", 1, "west", 0).Build();
}
