namespace SatisfactoryLedger.World.Domain.Rails;

public static class RailDesignRiskKinds
{
    public const string NotCheckedWithoutRails = "The snapshot doesn't hold the rails: import the save again to check this.";

    private const string GameError = "The game's signal error (Satisfactory Wiki, Train Signals: States)";

    public static IReadOnlyList<RailDesignRiskKind> InOrder { get; } =
        [.. Enum.GetValues<RailDesignRiskKind>().OrderBy(kind => Of(kind).Order).ThenBy(kind => kind)];

    public static RailDesignRiskKindRow Of(RailDesignRiskKind kind) => kind switch
    {
        RailDesignRiskKind.NoExitSignal => new(
            "No exit signal",
            "\"Block has no exit signal\": trains are let into the block but no signal lets them out, so the game holds its entry signals red. Put a signal at each way out.",
            GameError,
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.SignalLoopsIntoItself => new(
            "Signal loops into itself",
            "\"Signal loops into itself\": a train let into the block can come back round to the same signal without passing another, so the block never ends. Put a second signal on the loop.",
            GameError,
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.MixedEntrySignals => new(
            "Mixed entry signals",
            "\"Block has conflicting entry signal types\": block and path signals both lead into the block, so the game holds them red. Make every signal into it the same kind.",
            GameError,
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.StationInAPathBlock => new(
            "Station in a path block",
            "\"Path block cannot contain stations\": a path signal leads into a block holding a train station. Put a block signal before the station.",
            GameError,
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.SignalOnNoTrack => new(
            "Signal on no track",
            "\"Signal has missing connections\": the signal stands at the end of a track, or the track beyond it is gone, so it leads nowhere. Remove it, or finish the track.",
            GameError,
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.DeadEnd => new(
            "A dead end",
            "A track end joined to nothing and closed by no buffer stop: a train can run onto it and has nowhere to go. Finish the track, or close it with a buffer stop.",
            "Satisfactory Wiki, Railway: Buffer stop",
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.TrackEndsNotJoined => new(
            "Track ends not joined",
            "Two track ends lie within 1 m of each other but aren't joined: the track looks whole, but no train passes. Rebuild one so it snaps to the other.",
            "Satisfactory Wiki, Railway: Building",
            RailDesignRiskOrder.StopsTrains),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A rail design risk kind without its row."),
    };
}
