namespace SatisfactoryLedger.World.Domain.Rails;

public static class RailDesignRiskKinds
{
    public const string NotCheckedWithoutRails = "The snapshot doesn't hold the rails: import the save again to check this.";

    private const string GameError = "The game's signal error (Satisfactory Wiki, Train Signals: States)";

    private static readonly Uri GameErrorLink = Wiki("Train_Signals", "States");

    public static IReadOnlyList<RailDesignRiskKind> InOrder { get; } =
        [.. Enum.GetValues<RailDesignRiskKind>().OrderBy(kind => Of(kind).Order).ThenBy(kind => kind)];

    public static RailDesignRiskKindRow Of(RailDesignRiskKind kind) => kind switch
    {
        RailDesignRiskKind.NoExitSignal => new(
            "No exit signal",
            "\"Block has no exit signal\": trains can drive into this block, but no signal leads out of it. The game keeps the signals into it red, so no train goes in. Put a signal at every way out of the block.",
            GameError,
            RailDesignRiskOrder.StopsTrains,
            GameErrorLink),
        RailDesignRiskKind.SignalLoopsIntoItself => new(
            "Signal loops into itself",
            "\"Signal loops into itself\": a train passing this signal can drive round and come back to it without passing any other signal, so the block never ends. Put a second signal somewhere on the loop.",
            GameError,
            RailDesignRiskOrder.StopsTrains,
            GameErrorLink),
        RailDesignRiskKind.MixedEntrySignals => new(
            "Mixed entry signals",
            "\"Block has conflicting entry signal types\": some signals into this block are block signals and some are path signals. The game keeps them all red. Make every signal into the block the same kind.",
            GameError,
            RailDesignRiskOrder.StopsTrains,
            GameErrorLink),
        RailDesignRiskKind.StationInAPathBlock => new(
            "Station in a path block",
            "\"Path block cannot contain stations\": a path signal leads into a block with a train station in it. The game keeps the signal red. Put a block signal before the station instead.",
            GameError,
            RailDesignRiskOrder.StopsTrains,
            GameErrorLink),
        RailDesignRiskKind.SignalOnNoTrack => new(
            "Signal on no track",
            "\"Signal has missing connections\": no track runs on past the signal, so no train drives past it and it stops nothing. Remove it, or finish the track.",
            GameError,
            RailDesignRiskOrder.Minor,
            GameErrorLink),
        RailDesignRiskKind.DeadEnd => new(
            "A dead end",
            "The track just stops here, with no buffer stop at the end. A train that drives onto it can't go any further. Finish the track, or put a buffer stop at the end.",
            "Satisfactory Wiki, Buffer Stop",
            RailDesignRiskOrder.StopsTrains,
            Wiki("Buffer_Stop")),
        RailDesignRiskKind.TrackEndsNotJoined => new(
            "Track ends not joined",
            "Two track ends almost touch, less than 1 m apart, but aren't connected. It looks like one track, but trains can't cross the gap. Rebuild one of the pieces so it snaps onto the other.",
            "Satisfactory Wiki, Railway: Construction",
            RailDesignRiskOrder.StopsTrains,
            Wiki("Railway", "Construction")),
        RailDesignRiskKind.StationReachedOnlyBackwards => new(
            "Station reached only backwards",
            "A train has to arrive at a station heading the way it docks, and no track brings it there that way without passing a signal from behind. So no train can dock here. Turn the station round, or lay track that arrives at the end trains dock from.",
            "Satisfactory Wiki, Train Station: Docking",
            RailDesignRiskOrder.StopsTrains,
            Wiki("Train_Station", "Docking")),
        RailDesignRiskKind.TwoWayTrackSignalledOneWay => new(
            "Two-way track signalled one way",
            "On this two-way track, signals stand in pairs facing both ways, but here a signal faces one way only. A train coming from the other side gets no signal here and can run into a train ahead. Put a signal facing the other way next to it.",
            "Satisfactory Wiki, Train Signals: Tracks",
            RailDesignRiskOrder.CanLockOrCollide,
            Wiki("Train_Signals", "Tracks")),
        RailDesignRiskKind.JunctionGuardedByBlockSignals => new(
            "Junction guarded by block signals",
            "Two or more block signals lead into the same junction. The game can let a train through each of them at once, and the trains get stuck or crash at the switch. Turn them into path signals.",
            "Satisfactory Wiki, Train Signals: Junctions",
            RailDesignRiskOrder.CanLockOrCollide,
            Wiki("Train_Signals", "Junctions")),
        RailDesignRiskKind.DeadEndStation => new(
            "Dead-end station",
            "After docking here, a train can't drive on to any other station. Only a train with a locomotive at each end can leave, by driving back out; a train with one locomotive at the front gets stuck. Build a loop past the station so trains can turn round, or give its trains a locomotive at each end.",
            "Satisfactory Wiki, Train Station: Double-headed trains",
            RailDesignRiskOrder.CanLockOrCollide,
            Wiki("Train_Station", "Double-headed_trains")),
        RailDesignRiskKind.TwoWayTrackSplitIntoBlocks => new(
            "Two-way track split into blocks",
            "This two-way track is split into more than one block. Trains coming from both ends can each drive into a block and then meet head-on, and neither can go on. Keep it as one block, split it only with path signals, or add a passing siding.",
            "Satisfactory Wiki, Train Signals: Tracks",
            RailDesignRiskOrder.CanLockOrCollide,
            Wiki("Train_Signals", "Tracks")),
        RailDesignRiskKind.RingOfBlocks => new(
            "Ring of blocks",
            "A circle of blocks that trains drive round, from each block into the next. If every block in the circle holds one of those trains at the same time, each one waits for the block ahead to clear, and none can move. Make some of its signals path signals, or add blocks to the circle.",
            "Satisfactory Wiki, Train Signals: Advanced description",
            RailDesignRiskOrder.CanLockOrCollide,
            Wiki("Train_Signals", "Advanced_description")),
        RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo => new(
            "Path signal where a block signal would do",
            "This path signal leads onto plain track, with no switch and no crossing. A block signal does the same job here, and also lets a train wait in that block. Swap it for a block signal.",
            "Satisfactory Wiki, Train Signals: Path Signal",
            RailDesignRiskOrder.Minor,
            Wiki("Train_Signals", "Path_Signal")),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A rail design risk kind without its row."),
    };

    private static Uri Wiki(string page, string? section = null) =>
        new(section is null ? $"https://satisfactory.wiki.gg/wiki/{page}" : $"https://satisfactory.wiki.gg/wiki/{page}#{section}");
}
