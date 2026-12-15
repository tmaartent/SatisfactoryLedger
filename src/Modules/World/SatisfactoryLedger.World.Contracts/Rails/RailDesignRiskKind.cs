namespace SatisfactoryLedger.World.Contracts.Rails;

public enum RailDesignRiskKind
{
    NoExitSignal,
    SignalLoopsIntoItself,
    MixedEntrySignals,
    StationInAPathBlock,
    SignalOnNoTrack,
    DeadEnd,
    TrackEndsNotJoined,
    StationReachedOnlyBackwards,
    TwoWayTrackSignalledOneWay,
    JunctionGuardedByBlockSignals,
    DeadEndStation,
    TwoWayTrackSplitIntoBlocks,
    RingOfBlocks,
    PathSignalWhereABlockSignalWouldDo,
}
