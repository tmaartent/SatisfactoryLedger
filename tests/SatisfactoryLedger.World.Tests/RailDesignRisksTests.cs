using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestRails;
using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A26")]
public class RailDesignRisksTests
{
    [Fact]
    public void A_dead_end_is_answered_at_its_track_end_in_metres_with_the_track_to_highlight_and_whether_its_network_is_unused()
    {
        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(WithADeadEnd()).RailDesignRisks.Risks);

        Assert.Equal(
            (Wire.RailDesignRiskKind.DeadEnd, Wire.RailRiskSite.TrackEnd, "side", 120.0, 0.0, true),
            (risk.Kind, risk.Site, risk.SitsAt, risk.Position?.X, risk.Position?.Y, risk.Unused));
        Assert.Equal(["side"], risk.Tracks);
    }

    [Fact]
    public void Track_ends_not_joined_are_answered_with_the_gap_in_metres()
    {
        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(WithEndsNotJoined()).RailDesignRisks.Risks);

        Assert.Equal(Wire.RailDesignRiskKind.TrackEndsNotJoined, risk.Kind);
        Assert.Equal([new DesignRiskNumberDocument("gap", 0.5, "m")], risk.Numbers);
    }

    [Fact]
    public void Every_kind_is_stored_checked_in_order_with_its_title_summary_source_its_link_order_and_count()
    {
        RiskReportResult<Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder, Wire.RailDesignRiskResult> report = RailsOf(WithADeadEnd()).RailDesignRisks;

        Assert.Null(report.NotCheckedBecause);
        Assert.Equal(RailDesignRiskKinds.Ranking.NotChecked<RailDesignRisk>(string.Empty).Kinds.Select(kind => kind.Kind.As<Wire.RailDesignRiskKind>()), report.Kinds.Select(kind => kind.Kind));
        RiskKindDocument<Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder> deadEnd = report.Kinds.Single(kind => kind.Kind == Wire.RailDesignRiskKind.DeadEnd);
        Assert.Equal(
            ("A dead end", "Satisfactory Wiki, Buffer Stop", "https://satisfactory.wiki.gg/wiki/Buffer_Stop", Wire.RailDesignRiskOrder.StopsTrains, 1),
            (deadEnd.Title, deadEnd.Source, deadEnd.SourceUrl, deadEnd.Order, deadEnd.Count));
        Assert.Equal(RailDesignRiskKinds.Of(RailDesignRiskKind.DeadEnd).Summary, deadEnd.Summary);
        Assert.All(report.Kinds.Where(kind => kind.Kind != Wire.RailDesignRiskKind.DeadEnd), kind => Assert.Equal(0, kind.Count));
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_stores_every_kind_not_checked_with_its_reason()
    {
        RiskReportResult<Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder, Wire.RailDesignRiskResult> report = RailsOf(Document with { Rails = null }).RailDesignRisks;

        Assert.Equal("The snapshot doesn't hold the rails: import the save again to check this.", report.NotCheckedBecause);
        Assert.Empty(report.Risks);
        Assert.Equal(Enum.GetValues<RailDesignRiskKind>().Length, report.Kinds.Count);
        Assert.All(report.Kinds, kind => Assert.Equal(0, kind.Count));
    }

    [Fact]
    public void The_rail_design_risks_answer_copies_the_stored_kinds_and_risks()
    {
        Wire.RailsResult stored = RailsOf(WithADeadEnd());
        RiskKindDocument<Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder> kind = stored.RailDesignRisks.Kinds[0] with { Title = "A title stored long ago", Count = 7 };

        RailDesignRisksResponse answer = RailDesignRisksResponse.From(stored with { RailDesignRisks = stored.RailDesignRisks with { Kinds = [kind] } });

        RiskKindResponse<Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder> answered = Assert.Single(answer.Kinds);
        Assert.Equal(
            (kind.Kind, kind.Title, kind.Summary, kind.Source, kind.SourceUrl, kind.Order, 7),
            (answered.Kind, answered.Title, answered.Summary, answered.Source, answered.SourceUrl, answered.Order, answered.Count));
        Assert.Equal((Wire.RailDesignRiskKind.DeadEnd, Wire.RailRiskSite.TrackEnd), (Assert.Single(answer.Risks).Kind, answer.Risks[0].Site));
        Assert.Null(answer.NotCheckedBecause);
    }

    [Fact]
    public void The_rail_design_risks_answer_says_why_they_were_not_checked()
    {
        RailDesignRisksResponse answer = RailDesignRisksResponse.From(RailsOf(Document with { Rails = null }));

        Assert.Equal("The snapshot doesn't hold the rails: import the save again to check this.", answer.NotCheckedBecause);
    }

    [Fact]
    public void A_signal_error_is_answered_with_the_signals_into_its_block_to_draw_red()
    {
        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(WithNoExitSignal()).RailDesignRisks.Risks);

        Assert.Equal((Wire.RailDesignRiskKind.NoExitSignal, Wire.RailRiskSite.Block, "signal", 50.0), (risk.Kind, risk.Site, risk.SitsAt, risk.Position?.X));
        Assert.Equal(["beyond"], risk.Tracks);
        Assert.Equal(["signal", "signal 2"], risk.SignalsInError);
    }

    [Fact]
    public void Risks_that_are_no_signal_errors_have_no_signals_to_draw_red()
    {
        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(WithADeadEnd()).RailDesignRisks.Risks);

        Assert.Empty(risk.SignalsInError);
    }

    [Fact]
    public void A_dead_end_station_is_answered_with_the_one_headed_trains_that_stop_there()
    {
        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(WithADeadEndStation()).RailDesignRisks.Risks);

        Assert.Equal(
            (Wire.RailDesignRiskKind.DeadEndStation, Wire.RailRiskSite.Station, "copper hill", 100.0),
            (risk.Kind, risk.Site, risk.SitsAt, risk.Position?.X));
        Assert.Equal(["Coal Express"], risk.Trains);
    }

    [Fact]
    public void The_test_worlds_train_stations_are_reached_through_their_platforms()
    {
        Assert.DoesNotContain(
            RailsOf(Document).RailDesignRisks.Risks.Concat(RailsOf(PipeTestWorld.Document).RailDesignRisks.Risks),
            risk => risk.Kind == Wire.RailDesignRiskKind.StationReachedOnlyBackwards);
    }

    [Fact]
    public void Risks_that_are_not_about_stations_name_no_trains()
    {
        Assert.Empty(Assert.Single(RailsOf(WithADeadEnd()).RailDesignRisks.Risks).Trains);
    }

    [Fact]
    public void A_signal_on_no_known_track_is_answered_without_a_place_or_tracks()
    {
        SnapshotDocument snapshot = WithRails(new SavedRails([Straight("main", 0, 50)], [])
        {
            Signals = [new Signal(BuildableId.Of("lost"), SignalKind.Block, [new TrackEnd(BuildableId.Of("removed"), 1)], [new TrackEnd(BuildableId.Of("removed too"), 0)], IsTwoWay: false)],
        });

        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(snapshot).RailDesignRisks.Risks, risk => risk.Kind == Wire.RailDesignRiskKind.SignalOnNoTrack);

        Assert.Equal(("lost", null), (risk.SitsAt, risk.Position));
        Assert.Empty(risk.Tracks);
    }

    [Fact]
    public void A_signal_on_no_known_track_is_answered_where_it_stands_when_the_save_says()
    {
        SnapshotDocument snapshot = WithRails(new SavedRails([Straight("main", 0, 50)], [])
        {
            Signals = [new Signal(BuildableId.Of("lost"), SignalKind.Block, [], [], IsTwoWay: false) { StandsAt = new PointInMetres(300, -20.5, 5) }],
        });

        Wire.RailDesignRiskResult risk = Assert.Single(RailsOf(snapshot).RailDesignRisks.Risks, risk => risk.Kind == Wire.RailDesignRiskKind.SignalOnNoTrack);

        Assert.Equal((300.0, -20.5, 5.0), (risk.Position?.X, risk.Position?.Y, risk.Position?.Z));
    }

    private static SnapshotDocument WithADeadEndStation()
    {
        TrackEnd minesWestEnd = new(BuildableId.Of("mine"), 0);
        PointInMetres dockedTravellingEast = new(-1, 0, 0);
        TrainStation Station(string id, string name, string track) => new(BuildableId.Of(id), name, BuildableId.Of(track), dockedTravellingEast, []) { Identifier = BuildableId.Of(id + " identifier") };
        return WithRails(new SavedRails(
            [Straight("mine", 0, 100), Straight("stub", 100, 200), Straight("loop", 200, 300)],
            [
                new TrackJoin(new TrackEnd(BuildableId.Of("mine"), 1), new TrackEnd(BuildableId.Of("stub"), 0)),
                new TrackJoin(minesWestEnd, new TrackEnd(BuildableId.Of("loop"), 0)),
                new TrackJoin(minesWestEnd, new TrackEnd(BuildableId.Of("loop"), 1)),
            ])
        {
            Stations = [Station("coal mine", "Coal Mine", "mine"), Station("copper hill", "Copper Hill", "stub")],
            BufferStops = [new BufferStop(BuildableId.Of("stop"), new TrackEnd(BuildableId.Of("stub"), 1))],
            Trains =
            [
                new Train(
                    BuildableId.Of("coal express"),
                    "Coal Express",
                    [new Car(BuildableId.Of("locomotive"), CarKind.Locomotive, FacesBackwards: false)],
                    [BuildableId.Of("coal mine identifier"), BuildableId.Of("copper hill identifier")]),
            ],
        });
    }

    private static SnapshotDocument WithNoExitSignal()
    {
        TrackEnd approach = new(BuildableId.Of("approach"), 1);
        TrackEnd beyond = new(BuildableId.Of("beyond"), 0);
        TrackEnd beyondsFarEnd = new(BuildableId.Of("beyond"), 1);
        TrackEnd further = new(BuildableId.Of("further"), 0);
        return WithRails(new SavedRails(
            [Straight("approach", 0, 50), Straight("beyond", 50, 150), Straight("further", 150, 200)],
            [new TrackJoin(approach, beyond), new TrackJoin(beyondsFarEnd, further)])
        {
            Signals =
            [
                new Signal(BuildableId.Of("signal"), SignalKind.Block, [approach], [beyond], IsTwoWay: false),
                new Signal(BuildableId.Of("signal 2"), SignalKind.Block, [further], [beyondsFarEnd], IsTwoWay: false),
            ],
            BufferStops =
            [
                new BufferStop(BuildableId.Of("west stop"), new TrackEnd(BuildableId.Of("approach"), 0)),
                new BufferStop(BuildableId.Of("east stop"), new TrackEnd(BuildableId.Of("further"), 1)),
            ],
        });
    }

    private static SnapshotDocument WithADeadEnd() => WithRails(new SavedRails(
        [Straight("main", 0, 50), Straight("side", 50, 120)],
        [new TrackJoin(new TrackEnd(BuildableId.Of("main"), 1), new TrackEnd(BuildableId.Of("side"), 0))])
    {
        BufferStops = [new BufferStop(BuildableId.Of("stop"), new TrackEnd(BuildableId.Of("main"), 0))],
    });

    private static SnapshotDocument WithEndsNotJoined() => WithRails(new SavedRails([Straight("west", 0, 50), Straight("east", 50.5, 120)], [])
    {
        BufferStops =
        [
            new BufferStop(BuildableId.Of("west stop"), new TrackEnd(BuildableId.Of("west"), 0)),
            new BufferStop(BuildableId.Of("east stop"), new TrackEnd(BuildableId.Of("east"), 1)),
        ],
    });

    private static SnapshotDocument WithRails(SavedRails rails) =>
        SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());

    private static SavedTrack Straight(string id, double fromMetres, double toMetres)
    {
        SavedPosition along = new((toMetres - fromMetres) * 100, 0, 0);
        return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, 0, 0), along, along)]);
    }
}
