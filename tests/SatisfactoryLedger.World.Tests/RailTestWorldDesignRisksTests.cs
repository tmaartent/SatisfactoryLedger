using static SatisfactoryLedger.World.Tests.TestRails;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A26")]
public class RailTestWorldDesignRisksTests
{
    private const string A2Wrong = "A2 Wrong";

    private const string A2Right = "A2 Right";

    private const string A8Wrong = "A8 Wrong. This is the closest they get without snapping";

    private static readonly IReadOnlyList<Wire.RailDesignRiskResult> Risks = RailsOf(RailTestWorld.Document).RailDesignRisks.Risks;

    private static readonly Wire.RailDesignRiskKind[] GameErrors =
    [
        Wire.RailDesignRiskKind.NoExitSignal,
        Wire.RailDesignRiskKind.SignalLoopsIntoItself,
        Wire.RailDesignRiskKind.MixedEntrySignals,
        Wire.RailDesignRiskKind.StationInAPathBlock,
        Wire.RailDesignRiskKind.SignalOnNoTrack,
    ];

    public static TheoryData<string, string> RisksPerSign => new()
    {
        { "A1 Wrong", "NoExitSignal:1" },
        { "A1 Right", "" },
        { A2Wrong, "NoExitSignal:1" },
        { A2Right, "NoExitSignal:1" },
        { "A3 Wrong", "SignalLoopsIntoItself:1" },
        { "A3 Right", "" },
        { "A4 Wrong", "MixedEntrySignals:1" },
        { "A4 Right", "" },
        { "A5 Wrong", "StationInAPathBlock:1" },
        { "A5 Right", "" },
        { "A7 Wrong", "DeadEnd:2" },
        { "A7 Right", "" },
        { A8Wrong, "DeadEnd:2" },
        { "A8 Right", "DeadEnd:2" },
        { "A9 Wrong", "DeadEnd:2,DeadEndStation:2,StationReachedOnlyBackwards:2,TwoWayTrackSignalledOneWay:2,TwoWayTrackSplitIntoBlocks:1" },
        { "A9 Right", "DeadEnd:2,DeadEndStation:2,TwoWayTrackSplitIntoBlocks:1" },
        { "A10 Wrong", "JunctionGuardedByBlockSignals:1" },
        { "A10 Right", "" },
        { "A11 Wrong", "PathSignalWhereABlockSignalWouldDo:1" },
        { "A11 Right", "" },
        { "A12 Wrong", "DeadEnd:2,StationReachedOnlyBackwards:1" },
        { "A12 Right", "DeadEnd:2" },
        { "A13 Wrong", "DeadEnd:1,DeadEndStation:1" },
        { "A13 Right", "" },
        { "A14 Wrong", "TwoWayTrackSplitIntoBlocks:1" },
        { "A14 Right", "TwoWayTrackSplitIntoBlocks:1" },
        { "A15 Wrong", "RingOfBlocks:1" },
        { "A15 Right", "" },
    };

    [Theory]
    [MemberData(nameof(RisksPerSign))]
    public void An_item_s_network_hits_exactly_the_rules_its_build_should(string sign, string expected)
    {
        Assert.Equal(expected, string.Join(",", RiskGroupsOn(sign).Select(group => $"{group.Key}:{group.Count()}").Order(StringComparer.Ordinal)));
    }

    [Theory]
    [InlineData("A1 Wrong", "NoExitSignal")]
    [InlineData("A1 Right", "")]
    [InlineData(A2Wrong, "NoExitSignal")]
    [InlineData(A2Right, "NoExitSignal")]
    [InlineData("A3 Wrong", "SignalLoopsIntoItself")]
    [InlineData("A3 Right", "")]
    [InlineData("A4 Wrong", "MixedEntrySignals")]
    [InlineData("A4 Right", "")]
    [InlineData("A5 Wrong", "StationInAPathBlock")]
    [InlineData("A5 Right", "")]
    [InlineData("A7 Wrong", "")]
    [InlineData("A7 Right", "")]
    [InlineData(A8Wrong, "")]
    [InlineData("A8 Right", "")]
    [InlineData("A9 Wrong", "")]
    [InlineData("A9 Right", "")]
    [InlineData("A10 Wrong", "")]
    [InlineData("A10 Right", "")]
    [InlineData("A11 Wrong", "")]
    [InlineData("A11 Right", "")]
    [InlineData("A12 Wrong", "")]
    [InlineData("A12 Right", "")]
    [InlineData("A13 Wrong", "")]
    [InlineData("A13 Right", "")]
    [InlineData("A14 Wrong", "")]
    [InlineData("A14 Right", "")]
    [InlineData("A15 Wrong", "")]
    [InlineData("A15 Right", "")]
    public void The_signal_errors_on_an_item_are_the_ones_the_game_showed_the_owner(string sign, string shown)
    {
        string[] errors = RiskGroupsOn(sign).Select(group => group.Key).Where(kind => GameErrors.Contains(kind)).Select(kind => kind.ToString()).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(shown, string.Join(",", errors));
    }

    [Fact]
    public void A_terminus_has_no_exit_signal_with_or_without_a_station()
    {
        Assert.Single(RiskGroupsOn(A2Wrong), group => group.Key == Wire.RailDesignRiskKind.NoExitSignal);
        Assert.Single(RiskGroupsOn(A2Right), group => group.Key == Wire.RailDesignRiskKind.NoExitSignal);
    }

    [Theory]
    [InlineData(A8Wrong)]
    [InlineData("A8 Right")]
    public void Track_ends_the_game_snaps_together_are_not_reported_as_unjoined(string sign)
    {
        Assert.DoesNotContain(RiskGroupsOn(sign), group => group.Key == Wire.RailDesignRiskKind.TrackEndsNotJoined);
    }

    [Fact]
    public void A_signal_left_where_its_track_was_removed_is_a_risk_at_the_sign()
    {
        Wire.RailDesignRiskResult risk = Assert.Single(Risks, risk => risk.Kind == Wire.RailDesignRiskKind.SignalOnNoTrack && risk.Position is { } at && RailTestWorld.IsWithinReachOf("A6 Wrong", at.X, at.Y));

        Assert.Single(risk.SignalsInError);
    }

    private static IEnumerable<IGrouping<Wire.RailDesignRiskKind, Wire.RailDesignRiskResult>> RiskGroupsOn(string sign)
    {
        HashSet<string> tracks = RailTestWorld.Network(sign).Tracks.Select(track => track.Id.Id).ToHashSet();

        return Risks
            .Where(risk => risk.Tracks.Any(tracks.Contains) || tracks.Contains(risk.SitsAt))
            .GroupBy(risk => risk.Kind);
    }
}
