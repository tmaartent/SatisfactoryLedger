using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class RailDesignRiskKindsTests
{
    private static IEnumerable<RailDesignRiskKind> KindsInOrder => RailDesignRiskKinds.Ranking.NotChecked<RailDesignRisk>(string.Empty).Kinds.Select(kind => kind.Kind);

    public static TheoryData<RailDesignRiskKind> EveryKind => [.. Enum.GetValues<RailDesignRiskKind>()];

    [Theory]
    [MemberData(nameof(EveryKind))]
    public void Every_kind_has_a_title_a_summary_and_its_source(RailDesignRiskKind kind)
    {
        RiskKindRow<RailDesignRiskOrder> row = RailDesignRiskKinds.Of(kind);

        Assert.All([row.Title, row.Summary, row.Source], text => Assert.False(string.IsNullOrWhiteSpace(text)));
    }

    [Theory]
    [MemberData(nameof(EveryKind))]
    public void Every_kind_links_its_source_on_the_Satisfactory_Wiki(RailDesignRiskKind kind)
    {
        RiskKindRow<RailDesignRiskOrder> row = RailDesignRiskKinds.Of(kind);

        Assert.Equal(("https", "satisfactory.wiki.gg"), (row.SourceUrl.Scheme, row.SourceUrl.Host));
        Assert.StartsWith("/wiki/", row.SourceUrl.AbsolutePath, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(RailDesignRiskKind.DeadEnd)]
    [InlineData(RailDesignRiskKind.TrackEndsNotJoined)]
    public void Dead_ends_and_track_ends_not_joined_stop_trains(RailDesignRiskKind kind)
    {
        Assert.Equal(RailDesignRiskOrder.StopsTrains, RailDesignRiskKinds.Of(kind).Order);
    }

    [Theory]
    [InlineData(RailDesignRiskKind.TwoWayTrackSignalledOneWay, RailDesignRiskOrder.CanLockOrCollide)]
    [InlineData(RailDesignRiskKind.JunctionGuardedByBlockSignals, RailDesignRiskOrder.CanLockOrCollide)]
    [InlineData(RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo, RailDesignRiskOrder.Minor)]
    public void The_signal_patterns_can_lock_or_collide_but_a_needless_path_signal_is_minor(RailDesignRiskKind kind, RailDesignRiskOrder order)
    {
        Assert.Equal(order, RailDesignRiskKinds.Of(kind).Order);
    }

    [Theory]
    [InlineData(RailDesignRiskKind.StationReachedOnlyBackwards, RailDesignRiskOrder.StopsTrains)]
    [InlineData(RailDesignRiskKind.DeadEndStation, RailDesignRiskOrder.CanLockOrCollide)]
    public void A_station_reached_only_backwards_stops_trains_and_a_dead_end_station_can_lock(RailDesignRiskKind kind, RailDesignRiskOrder order)
    {
        Assert.Equal(order, RailDesignRiskKinds.Of(kind).Order);
    }

    [Theory]
    [InlineData(RailDesignRiskKind.TwoWayTrackSplitIntoBlocks)]
    [InlineData(RailDesignRiskKind.RingOfBlocks)]
    public void The_structural_deadlocks_can_lock_or_collide(RailDesignRiskKind kind)
    {
        Assert.Equal(RailDesignRiskOrder.CanLockOrCollide, RailDesignRiskKinds.Of(kind).Order);
    }

    [Theory]
    [InlineData(RailDesignRiskKind.NoExitSignal, "Block has no exit signal")]
    [InlineData(RailDesignRiskKind.SignalLoopsIntoItself, "Signal loops into itself")]
    [InlineData(RailDesignRiskKind.MixedEntrySignals, "Block has conflicting entry signal types")]
    [InlineData(RailDesignRiskKind.StationInAPathBlock, "Path block cannot contain stations")]
    public void A_signal_error_quotes_the_games_wording_and_stops_trains(RailDesignRiskKind kind, string wording)
    {
        RiskKindRow<RailDesignRiskOrder> row = RailDesignRiskKinds.Of(kind);

        Assert.StartsWith($"\"{wording}\"", row.Summary, StringComparison.Ordinal);
        Assert.Equal(RailDesignRiskOrder.StopsTrains, row.Order);
        Assert.StartsWith("The game's signal error", row.Source, StringComparison.Ordinal);
    }

    [Fact]
    public void A_signal_on_no_track_quotes_the_games_wording_and_is_minor_since_no_train_passes_it()
    {
        RiskKindRow<RailDesignRiskOrder> row = RailDesignRiskKinds.Of(RailDesignRiskKind.SignalOnNoTrack);

        Assert.StartsWith("\"Signal has missing connections\"", row.Summary, StringComparison.Ordinal);
        Assert.Equal(RailDesignRiskOrder.Minor, row.Order);
        Assert.StartsWith("The game's signal error", row.Source, StringComparison.Ordinal);
    }

    [Fact]
    public void The_games_signal_errors_that_stop_trains_come_first()
    {
        Assert.Equal(
            [RailDesignRiskKind.NoExitSignal, RailDesignRiskKind.SignalLoopsIntoItself, RailDesignRiskKind.MixedEntrySignals, RailDesignRiskKind.StationInAPathBlock],
            KindsInOrder.Take(4));
    }

    [Fact]
    public void Every_kind_is_listed_once_in_order()
    {
        Assert.Equal(
            Enum.GetValues<RailDesignRiskKind>().OrderBy(kind => kind),
            KindsInOrder.Order());
        Assert.Equal(
            KindsInOrder.Select(kind => RailDesignRiskKinds.Of(kind).Order).Order(),
            KindsInOrder.Select(kind => RailDesignRiskKinds.Of(kind).Order));
    }
}
