using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class RailDesignRisksTests
{
    [Fact]
    public void A_track_end_joined_to_nothing_is_a_dead_end_at_that_end()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b").BufferStop("stop", "a", 0).Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal(
            (RailDesignRiskKind.DeadEnd, RailRiskSite.TrackEnd, "b", new PointInMetres(200, 0, 0)),
            (risk.Kind, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["b"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void Track_ends_closed_by_buffer_stops_are_no_dead_ends()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b")
            .BufferStop("west", "a", 0).BufferStop("east", "b", 1)
            .Build();

        Assert.Empty(RailDesignRisks.Find(layout).Risks);
    }

    [Fact]
    public void The_open_end_of_a_platform_row_is_a_dead_end()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("approach").Track("station").Track("platform").Line("approach", "station", "platform")
            .Station("Copper Hill", "station", ("freight", PlatformKind.Freight, "platform"))
            .BufferStop("stop", "approach", 0)
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.DeadEnd, "platform"), (risk.Kind, risk.SitsAt.Id));
    }

    [Fact]
    public void A_spare_piece_lying_on_another_track_from_a_switch_is_no_dead_end()
    {
        RailLayout layout = SpareFromTheJoint(new PointInMetres(88, 0.5, 0));

        Assert.DoesNotContain(RailDesignRiskKind.DeadEnd, RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void A_signal_at_the_switch_onto_a_spare_piece_puts_it_in_no_block_and_in_no_risk()
    {
        RailLayout layout = SpareFromTheJoint(
            new PointInMetres(88, 0.5, 0),
            builder => builder.Signal(
                "at the switch",
                SignalKind.Block,
                [new TrackEnd(BuildableId.Of("west"), 1)],
                [new TrackEnd(BuildableId.Of("east"), 0), new TrackEnd(BuildableId.Of("spare"), 0)]));

        Assert.DoesNotContain(layout.Blocks.SelectMany(block => block.Tracks), track => track.Id.Id == "spare");
        Assert.DoesNotContain(RailDesignRisks.Find(layout).Risks, risk => risk.Tracks.Any(track => track.Id == "spare"));
    }

    [Fact]
    public void A_spare_piece_leaving_the_track_beside_it_is_a_dead_end()
    {
        RailLayout layout = SpareFromTheJoint(new PointInMetres(88, 8, 0));

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.DeadEnd);
        Assert.Equal("spare", risk.SitsAt.Id);
    }

    [Fact]
    public void Two_open_track_ends_within_a_metre_are_one_risk_of_track_ends_not_joined_with_the_gap()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", Straight(0, 100)).Track("b", Straight(100.6, 200))
            .BufferStop("west", "a", 0).BufferStop("east", "b", 1)
            .Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.Equal((RailDesignRiskKind.TrackEndsNotJoined, RailRiskSite.TrackEnd), (risk.Kind, risk.Site));
        Assert.Equal(["a", "b"], risk.Tracks.Select(track => track.Id));
        DesignRiskNumber gap = Assert.Single(risk.Numbers);
        Assert.Equal(("gap", 0.6), (gap.Name, Math.Round(gap.Metres!.Value, 3)));
    }

    [Fact]
    public void Track_ends_not_joined_are_found_whatever_way_they_face()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", Straight(0, 100)).Track("b", Straight(200, 100.5))
            .BufferStop("west", "a", 0).BufferStop("east", "b", 0)
            .Build();

        Assert.Equal([RailDesignRiskKind.TrackEndsNotJoined], RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void Open_track_ends_more_than_a_metre_apart_are_two_dead_ends()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", Straight(0, 100)).Track("b", Straight(101.5, 200))
            .BufferStop("west", "a", 0).BufferStop("east", "b", 1)
            .Build();

        Assert.Equal([RailDesignRiskKind.DeadEnd, RailDesignRiskKind.DeadEnd], RailDesignRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void Snapped_tracks_are_neither_a_dead_end_nor_ends_not_joined()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", Straight(0, 100)).Track("b", Straight(100, 200)).Line("a", "b")
            .BufferStop("west", "a", 0).BufferStop("east", "b", 1)
            .Build();

        Assert.Empty(RailDesignRisks.Find(layout).Risks);
    }

    [Fact]
    public void A_layout_checks_the_whole_family()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Build();

        Assert.Null(RailDesignRisks.Find(layout).NotCheckedBecause);
    }

    [Fact]
    public void Each_kind_counts_its_risks()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", Straight(0, 100)).Track("b", Straight(100, 200))
            .Build();

        RiskReport<RailDesignRiskKind, RailDesignRisk> report = RailDesignRisks.Find(layout);

        Assert.Equal(RailDesignRiskKinds.Ranking.NotChecked<RailDesignRisk>(string.Empty).Kinds.Select(kind => kind.Kind), report.Kinds.Select(kind => kind.Kind));
        Assert.Equal(
            (2, 1),
            (report.Kinds.Single(kind => kind.Kind == RailDesignRiskKind.DeadEnd).Count, report.Kinds.Single(kind => kind.Kind == RailDesignRiskKind.TrackEndsNotJoined).Count));
    }

    private static CurvePoint[] Straight(double fromX, double toX)
    {
        PointInMetres along = new(toX - fromX, 0, 0);
        return [new CurvePoint(new PointInMetres(fromX, 0, 0), along, along), new CurvePoint(new PointInMetres(toX, 0, 0), along, along)];
    }

    private static RailLayout SpareFromTheJoint(PointInMetres farEnd, Func<RailLayoutBuilder, RailLayoutBuilder>? more = null)
    {
        PointInMetres joint = new(100, 0, 0);
        PointInMetres along = new(farEnd.X - joint.X, farEnd.Y - joint.Y, 0);
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("west").Track("east").Line("west", "east")
            .Track("spare", new CurvePoint(joint, along, along), new CurvePoint(farEnd, along, along))
            .Join("spare", 0, "east", 0)
            .BufferStop("west stop", "west", 0).BufferStop("east stop", "east", 1);
        return (more ?? (same => same))(builder).Build();
    }
}
