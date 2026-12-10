using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class SignalPatternTests
{
    [Fact]
    public void A_lone_signal_on_a_run_where_another_point_is_signalled_both_ways_is_two_way_track_signalled_one_way()
    {
        RailLayout layout = TwoWayRun(pairAtBothPoints: false);

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.TwoWayTrackSignalledOneWay);

        Assert.Equal(
            (RailDesignRiskKind.TwoWayTrackSignalledOneWay, RailRiskSite.Signal, "s3", new PointInMetres(300, 0, 0)),
            (risk.Kind, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["c", "d"], risk.Tracks.Select(track => track.Id));
        Assert.Empty(risk.SignalsInError);
    }

    [Fact]
    public void A_run_with_a_pair_of_signals_at_every_point_is_fine()
    {
        Assert.DoesNotContain(RailDesignRiskKind.TwoWayTrackSignalledOneWay, RailDesignRisks.Find(TwoWayRun(pairAtBothPoints: true)).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void A_run_where_every_signal_faces_one_way_is_not_two_way_track_signalled_one_way()
    {
        RailLayout layout = Closed(new RailLayoutBuilder().Track("west").Track("b").Track("c").Track("east").Line("west", "b", "c", "east")
            .Signal("s1", SignalKind.Block, "west", "b")
            .Signal("s3", SignalKind.Block, "c", "east"));

        Assert.Empty(RailDesignRisks.Find(layout).Risks);
    }

    [Fact]
    public void A_switch_ends_the_run_so_a_lone_signal_past_it_is_fine()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("trunk").Track("siding").Track("c")
            .Line("a", "b", "trunk").Join("trunk", 1, "siding", 0).Join("trunk", 1, "c", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Signal("s2", SignalKind.Block, "b", "a")
            .Signal("s3", SignalKind.Block, "b", "trunk")
            .Signal("s4", SignalKind.Block, "trunk", "b")
            .Signal("s5", SignalKind.Path, "trunk", "c")
            .Signal("s6", SignalKind.Path, "trunk", "siding")
            .BufferStop("west stop", "a", 0).BufferStop("siding stop", "siding", 1).BufferStop("east stop", "c", 1)
            .Build();

        Assert.DoesNotContain(RailDesignRiskKind.TwoWayTrackSignalledOneWay, RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void Two_tracks_merging_into_one_block_behind_block_signals_is_a_junction_guarded_by_block_signals()
    {
        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(Junction(SignalKind.Block)).Risks);

        Assert.Equal((RailDesignRiskKind.JunctionGuardedByBlockSignals, RailRiskSite.Block, "s1"), (risk.Kind, risk.Site, risk.SitsAt.Id));
        Assert.Equal(["trunk"], risk.Tracks.Select(track => track.Id));
        Assert.Empty(risk.SignalsInError);
        Assert.Equal([("entry block signals", 2)], risk.Numbers.Select(number => (number.Name, number.Count)));
        Assert.Equal(["s1", "s2"], risk.Signals.Select(signal => signal.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Two_tracks_merging_behind_path_signals_is_fine()
    {
        Assert.Empty(RailDesignRisks.Find(Junction(SignalKind.Path)).Risks);
    }

    [Fact]
    public void A_path_signal_into_a_block_with_no_switch_is_a_path_signal_where_a_block_signal_would_do()
    {
        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(Straight(SignalKind.Path)).Risks);

        Assert.Equal(
            (RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo, RailRiskSite.Block, "s1", new PointInMetres(100, 0, 0)),
            (risk.Kind, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["middle"], risk.Tracks.Select(track => track.Id));
        Assert.Empty(risk.SignalsInError);
        Assert.Equal(["s1"], risk.Signals.Select(signal => signal.Id));
    }

    [Fact]
    public void A_block_signal_on_a_straight_track_is_fine()
    {
        Assert.Empty(RailDesignRisks.Find(Straight(SignalKind.Block)).Risks);
    }

    [Fact]
    public void A_path_block_holding_a_train_station_is_left_to_the_games_error()
    {
        RailLayout layout = Closed(new RailLayoutBuilder()
            .Track("west").Track("station").Track("east").Line("west", "station", "east")
            .Signal("s1", SignalKind.Path, "west", "station")
            .Signal("s2", SignalKind.Block, "station", "east")
            .Station("Copper Hill", "station"));

        Assert.Equal([RailDesignRiskKind.StationInAPathBlock], RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(10, false)]
    public void A_path_block_whose_track_crosses_another_at_grade_needs_its_path_signal(double crossingHeight, bool needed)
    {
        PointInMetres across = new(0, 100, 0);
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("west").Track("middle").Track("east").Line("west", "middle", "east")
            .Track("crossing", new CurvePoint(new(150, -50, crossingHeight), across, across), new CurvePoint(new(150, 50, crossingHeight), across, across))
            .BufferStop("north stop", "crossing", 1).BufferStop("south stop", "crossing", 0)
            .Signal("s1", SignalKind.Path, "west", "middle")
            .Signal("s2", SignalKind.Block, "middle", "east");

        IEnumerable<RailDesignRiskKind> kinds = RailDesignRisks.Find(Closed(builder)).Risks.Select(risk => risk.Kind);

        Assert.Equal(needed, !kinds.Contains(RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo));
    }

    [Fact]
    public void The_minor_kind_comes_after_what_can_lock_or_collide()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("left").Track("right").Track("trunk").Track("middle").Track("beyond")
            .Join("left", 1, "trunk", 0).Join("right", 1, "trunk", 0).Line("trunk", "middle", "beyond")
            .Signal("a1", SignalKind.Block, "left", "trunk")
            .Signal("a2", SignalKind.Block, "right", "trunk")
            .Signal("a0", SignalKind.Path, "trunk", "middle")
            .Signal("a3", SignalKind.Block, "middle", "beyond")
            .BufferStop("left stop", "left", 0).BufferStop("right stop", "right", 0).BufferStop("beyond stop", "beyond", 1)
            .Build();

        Assert.Equal(
            [RailDesignRiskKind.JunctionGuardedByBlockSignals, RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo],
            RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    private static RailLayout TwoWayRun(bool pairAtBothPoints)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("west").Track("b").Track("c").Track("d").Line("west", "b", "c", "d")
            .Signal("s1", SignalKind.Block, "west", "b")
            .Signal("s2", SignalKind.Block, "b", "west")
            .Signal("s3", SignalKind.Block, "c", "d");
        if (pairAtBothPoints)
        {
            builder.Signal("s4", SignalKind.Block, "d", "c");
        }

        return builder.BufferStop("west stop", "west", 0).BufferStop("east stop", "d", 1).Build();
    }

    private static RailLayout Junction(SignalKind kind) => new RailLayoutBuilder()
        .Track("left").Track("right").Track("trunk").Track("beyond")
        .Join("left", 1, "trunk", 0).Join("right", 1, "trunk", 0).Line("trunk", "beyond")
        .Signal("s1", kind, "left", "trunk")
        .Signal("s2", kind, "right", "trunk")
        .Signal("s3", SignalKind.Block, "trunk", "beyond")
        .BufferStop("left stop", "left", 0).BufferStop("right stop", "right", 0).BufferStop("beyond stop", "beyond", 1)
        .Build();

    private static RailLayout Straight(SignalKind kind) => Closed(new RailLayoutBuilder()
        .Track("west").Track("middle").Track("east").Line("west", "middle", "east")
        .Signal("s1", kind, "west", "middle")
        .Signal("s2", SignalKind.Block, "middle", "east"));

    private static RailLayout Closed(RailLayoutBuilder builder) =>
        builder.BufferStop("west stop", "west", 0).BufferStop("east stop", "east", 1).Build();
}
