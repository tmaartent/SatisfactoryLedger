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
        RailDesignRiskKind.StationReachedOnlyBackwards => new(
            "Station reached only backwards",
            "No way from the rest of the network reaches the train station in its docking direction without passing a signal from behind, so no train can dock there. Turn the station round, or lay track to its docking end.",
            "Satisfactory Wiki, Train Station: Docking",
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.TwoWayTrackSignalledOneWay => new(
            "Two-way track signalled one way",
            "Signals face both ways elsewhere on this run of track, but here only one way: a train coming the other way passes no signal, so it can run into a train in the block ahead. Pair the signal with one facing the other way.",
            "Satisfactory Wiki, Train Signals: Bi-directional railways",
            RailDesignRiskOrder.CanLockOrCollide),
        RailDesignRiskKind.JunctionGuardedByBlockSignals => new(
            "Junction guarded by block signals",
            "Two or more block signals lead into a block holding a switch: the game may let a train in at each at once, and they lock or collide at the switch. Make them path signals.",
            "Satisfactory Wiki, Train Signals: Path signal",
            RailDesignRiskOrder.CanLockOrCollide),
        RailDesignRiskKind.DeadEndStation => new(
            "Dead-end station",
            "After docking, a train facing the station's way reaches no other train station: only a two-headed train leaves it, and a train with one locomotive facing forward stays stuck. Build a turning loop past it, or give its trains a locomotive at each end.",
            "Satisfactory Wiki, Trains: Turning around",
            RailDesignRiskOrder.CanLockOrCollide),
        RailDesignRiskKind.TwoWayTrackSplitIntoBlocks => new(
            "Two-way track split into blocks",
            "A run of two-way track holds more than one block a train can stop in: trains entering from both ends each take a block and meet head-on, and neither can go on. Leave one block on the run, or split it only with path signals, or add a passing siding.",
            "Satisfactory Wiki, Train Signals: Bi-directional railways",
            RailDesignRiskOrder.CanLockOrCollide),
        RailDesignRiskKind.RingOfBlocks => new(
            "Ring of blocks",
            "Blocks a train can stop in lead one into the next and back to the first, and each step from one block into the next is driven by a train of its own: once each such train stands in its block, every train waits for the one ahead. Make some of them path blocks, or add blocks to the ring.",
            "Satisfactory Wiki, Train Signals: Deadlocks",
            RailDesignRiskOrder.CanLockOrCollide),
        RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo => new(
            "Path signal where a block signal would do",
            "A path signal leads into a block with no switch and no crossing track, where a block signal works the same and lets a train wait there. Make it a block signal.",
            "Satisfactory Wiki, Train Signals: Path signal",
            RailDesignRiskOrder.Minor),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A rail design risk kind without its row."),
    };
}
