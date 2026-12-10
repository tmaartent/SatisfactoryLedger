using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class StructuralDeadlockTests
{
    [Fact]
    public void A_two_way_stretch_split_by_block_signals_is_two_way_track_split_into_blocks()
    {
        RailLayout layout = TwoWayStretch(SignalKind.Block, SignalKind.Block);

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal(
            (RailDesignRiskKind.TwoWayTrackSplitIntoBlocks, RailRiskSite.Stretch, "s1", new PointInMetres(100, 0, 0)),
            (risk.Kind, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["east", "middle", "west"], risk.Tracks.Select(track => track.Id).Order(StringComparer.Ordinal));
        Assert.Equal([new DesignRiskNumber("blocks", Count: 3), new DesignRiskNumber("length", Metres: 300)], risk.Numbers);
    }

    [Fact]
    public void A_two_way_track_split_into_blocks_sits_at_its_first_entry_signal_not_at_a_signal_facing_out()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("west").Track("middle").Track("east").Line("west", "middle", "east")
            .Signal("s1", SignalKind.Block, "middle", "west")
            .Signal("s2", SignalKind.Block, "west", "middle")
            .Signal("s3", SignalKind.Block, "middle", "east")
            .Signal("s4", SignalKind.Block, "east", "middle")
            .BufferStop("west stop", "west", 0).BufferStop("east stop", "east", 1)
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal(("s2", new PointInMetres(100, 0, 0)), (risk.SitsAt.Id, risk.Place));
    }

    [Fact]
    public void A_two_way_stretch_split_only_by_path_signals_is_fine()
    {
        RailLayout layout = TwoWayStretch(SignalKind.Path, SignalKind.Path);

        Assert.DoesNotContain(RailDesignRiskKind.TwoWayTrackSplitIntoBlocks, KindsIn(layout));
    }

    [Fact]
    public void A_two_way_stretch_with_one_block_a_train_can_stop_in_is_fine()
    {
        RailLayout layout = TwoWayStretch(towardsTheMiddle: SignalKind.Block, outOfTheMiddle: SignalKind.Path);

        Assert.DoesNotContain(RailDesignRiskKind.TwoWayTrackSplitIntoBlocks, KindsIn(layout));
    }

    [Fact]
    public void A_ring_of_three_blocks_with_three_trains_driving_through_it_is_a_ring_of_blocks()
    {
        RailLayout layout = Ring(trains: 3, SignalKind.Block, SignalKind.Block, SignalKind.Block);

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.RingOfBlocks);

        Assert.Equal((RailRiskSite.Stretch, "s1", new PointInMetres(100, 0, 0)), (risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["a", "b", "c"], risk.Tracks.Select(track => track.Id).Order(StringComparer.Ordinal));
        Assert.Equal([new DesignRiskNumber("blocks", Count: 3), new DesignRiskNumber("trains", Count: 3)], risk.Numbers);
        Assert.Equal(["train 1", "train 2", "train 3"], risk.Trains);
    }

    [Fact]
    public void A_one_way_ring_with_more_blocks_than_trains_is_fine()
    {
        RailLayout layout = Ring(trains: 2, SignalKind.Block, SignalKind.Block, SignalKind.Block);

        Assert.DoesNotContain(RailDesignRiskKind.RingOfBlocks, KindsIn(layout));
    }

    [Fact]
    public void Path_blocks_in_a_ring_are_not_counted()
    {
        RailLayout withThree = Ring(trains: 3, SignalKind.Block, SignalKind.Block, SignalKind.Path, SignalKind.Block);
        RailLayout withTwo = Ring(trains: 2, SignalKind.Block, SignalKind.Block, SignalKind.Path, SignalKind.Block);

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(withThree).Risks, risk => risk.Kind == RailDesignRiskKind.RingOfBlocks);
        Assert.Equal([new DesignRiskNumber("blocks", Count: 3), new DesignRiskNumber("trains", Count: 3)], risk.Numbers);
        Assert.Equal(4, risk.Tracks.Count);
        Assert.DoesNotContain(RailDesignRiskKind.RingOfBlocks, KindsIn(withTwo));
    }

    [Fact]
    public void Trains_whose_routes_keep_out_of_a_ring_are_not_counted()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("b").Track("c").Track("link").Track("q").Track("r")
            .Line("a", "b", "c").Join("c", 1, "a", 0).Join("c", 1, "link", 0).Join("link", 1, "q", 0).Join("q", 1, "r", 0).Join("r", 1, "q", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Signal("s2", SignalKind.Block, "b", "c")
            .Signal("s3", SignalKind.Block, "c", "a")
            .Signal("s4", SignalKind.Block, "c", "link")
            .Station("Pond", "q").Station("Reed", "r")
            .Train("train 1", "L", "Pond", "Reed")
            .Train("train 2", "L", "Pond", "Reed")
            .Train("train 3", "L", "Pond", "Reed")
            .Build();

        Assert.DoesNotContain(RailDesignRiskKind.RingOfBlocks, KindsIn(layout));
    }

    [Fact]
    public void A_ring_whose_steps_no_train_makes_all_of_is_fine_though_trains_cross_it()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("b").Track("c").Track("in").Track("out")
            .Line("a", "b", "c").Join("c", 1, "a", 0)
            .Join("in", 1, "b", 0).Join("c", 1, "out", 0).Join("out", 1, "in", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Signal("s2", SignalKind.Block, "b", "c")
            .Signal("s3", SignalKind.Block, "c", "a")
            .Signal("s4", SignalKind.Block, "in", "b")
            .Signal("s5", SignalKind.Block, "c", "out")
            .Station("Pond", "in").Station("Reed", "out")
            .Train("train 1", "L", "Pond", "Reed")
            .Train("train 2", "L", "Pond", "Reed")
            .Train("train 3", "L", "Pond", "Reed")
            .Build();

        List<RailDesignRisk> rings = [.. RailDesignRisks.Find(layout).Risks.Where(risk => risk.Kind == RailDesignRiskKind.RingOfBlocks)];

        Assert.DoesNotContain(rings, ring => ring.Tracks.Any(track => track.Id == "a"));
        RailDesignRisk theirs = Assert.Single(rings);
        Assert.Equal(["b", "c", "in", "out"], theirs.Tracks.Select(track => track.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_ring_through_the_same_blocks_by_two_tracks_side_by_side_is_reported_once()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("left").Track("right").Track("c")
            .Line("c", "a").Join("a", 1, "left", 0).Join("a", 1, "right", 0).Join("left", 1, "c", 0).Join("right", 1, "c", 0)
            .Signal("s1", SignalKind.Block, "left", "c")
            .Signal("s2", SignalKind.Block, "right", "c")
            .Signal("s3", SignalKind.Block, "c", "a")
            .Station("Depot", "c").Station("Yard", "a")
            .Train("train 1", "L", "Depot", "Yard")
            .Train("train 2", "L", "Depot", "Yard")
            .Build();

        Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.RingOfBlocks);
    }

    [Fact]
    public void Two_way_track_is_no_ring_since_a_train_does_not_turn_round_in_it()
    {
        RailLayout layout = new RailLayoutBuilder().Track("west").Track("east").Line("west", "east")
            .Signal("s1", SignalKind.Block, "west", "east")
            .Signal("s2", SignalKind.Block, "east", "west")
            .Station("Depot", "west")
            .Train("train 1", "L", "Depot")
            .Train("train 2", "L", "Depot")
            .BufferStop("west stop", "west", 0).BufferStop("east stop", "east", 1)
            .Build();

        Assert.DoesNotContain(RailDesignRiskKind.RingOfBlocks, KindsIn(layout));
    }

    private static IEnumerable<RailDesignRiskKind> KindsIn(RailLayout layout) => RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind);

    private static RailLayout TwoWayStretch(SignalKind towardsTheMiddle, SignalKind outOfTheMiddle) => new RailLayoutBuilder()
        .Track("west").Track("middle").Track("east").Line("west", "middle", "east")
        .Signal("s1", towardsTheMiddle, "west", "middle")
        .Signal("s2", outOfTheMiddle, "middle", "west")
        .Signal("s3", outOfTheMiddle, "middle", "east")
        .Signal("s4", towardsTheMiddle, "east", "middle")
        .BufferStop("west stop", "west", 0).BufferStop("east stop", "east", 1)
        .Build();

    private static RailLayout Ring(int trains, params SignalKind[] signals)
    {
        string[] tracks = [.. signals.Select((_, place) => ((char)('a' + place)).ToString())];
        RailLayoutBuilder builder = new();
        foreach (string track in tracks)
        {
            builder.Track(track);
        }

        builder.Line(tracks).Join(tracks[^1], 1, tracks[0], 0);
        for (int place = 0; place < tracks.Length; place++)
        {
            builder.Signal($"s{place + 1}", signals[place], tracks[place], tracks[(place + 1) % tracks.Length]);
        }

        builder.Station("Depot", "b").Station("Yard", tracks[^1]);
        for (int train = 1; train <= trains; train++)
        {
            builder.Train($"train {train}", "L", "Depot", "Yard");
        }

        return builder.Build();
    }
}
