using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A26")]
public class RailDesignRisksTests
{
    [Fact]
    public void A_dead_end_is_answered_at_its_track_end_in_metres_with_the_track_to_highlight()
    {
        RailDesignRiskResponse risk = Assert.Single(SnapshotRailDesignRisks.For(WithADeadEnd()).Risks);

        Assert.Equal(
            (RailDesignRiskKind.DeadEnd, RailRiskSite.TrackEnd, "side", 120.0, 0.0, false),
            (risk.Kind, risk.Site, risk.SitsAt, risk.Position.X, risk.Position.Y, risk.Unused));
        Assert.Equal(["side"], risk.Tracks);
    }

    [Fact]
    public void Track_ends_not_joined_are_answered_with_the_gap_in_metres()
    {
        RailDesignRiskResponse risk = Assert.Single(SnapshotRailDesignRisks.For(WithEndsNotJoined()).Risks);

        Assert.Equal(RailDesignRiskKind.TrackEndsNotJoined, risk.Kind);
        Assert.Equal([new DesignRiskNumber("gap", 0.5, "m")], risk.Numbers);
    }

    [Fact]
    public void Every_kind_is_answered_in_order_with_its_title_summary_source_and_order()
    {
        IReadOnlyList<RailDesignRiskKindResponse> kinds = SnapshotRailDesignRisks.For(WithADeadEnd()).Kinds;

        Assert.Equal(RailDesignRiskKinds.InOrder, kinds.Select(kind => kind.Kind));
        RailDesignRiskKindResponse deadEnd = kinds.Single(kind => kind.Kind == RailDesignRiskKind.DeadEnd);
        RailDesignRiskKindRow row = RailDesignRiskKinds.Of(RailDesignRiskKind.DeadEnd);
        Assert.Equal(
            (row.Title, row.Summary, row.Source, RailDesignRiskOrder.StopsTrains, 1, true, (string?)null),
            (deadEnd.Title, deadEnd.Summary, deadEnd.Source, deadEnd.Order, deadEnd.Count, deadEnd.Checked, deadEnd.NotCheckedBecause));
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_answers_every_kind_not_checked_with_its_reason()
    {
        RailDesignRisksResponse report = SnapshotRailDesignRisks.For(Document with { Rails = null });

        Assert.Empty(report.Risks);
        Assert.All(report.Kinds, kind => Assert.Equal(
            (false, 0, "The snapshot doesn't hold the rails: import the save again to check this."),
            (kind.Checked, kind.Count, kind.NotCheckedBecause)));
    }

    [Fact]
    public void A_signal_error_is_answered_with_the_signals_into_its_block_to_draw_red()
    {
        RailDesignRiskResponse risk = Assert.Single(SnapshotRailDesignRisks.For(WithNoExitSignal()).Risks);

        Assert.Equal((RailDesignRiskKind.NoExitSignal, RailRiskSite.Block, "signal", 50.0), (risk.Kind, risk.Site, risk.SitsAt, risk.Position.X));
        Assert.Equal(["beyond"], risk.Tracks);
        Assert.Equal(["signal", "signal 2"], risk.SignalsInError);
    }

    [Fact]
    public void Risks_that_are_no_signal_errors_have_no_signals_to_draw_red()
    {
        RailDesignRiskResponse risk = Assert.Single(SnapshotRailDesignRisks.For(WithADeadEnd()).Risks);

        Assert.Empty(risk.SignalsInError);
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
        SnapshotDocument.FromJson((Document with { Rails = RailsDocument.From(rails) }).ToJson());

    private static SavedTrack Straight(string id, double fromMetres, double toMetres)
    {
        SavedPosition along = new((toMetres - fromMetres) * 100, 0, 0);
        return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, 0, 0), along, along)]);
    }
}
