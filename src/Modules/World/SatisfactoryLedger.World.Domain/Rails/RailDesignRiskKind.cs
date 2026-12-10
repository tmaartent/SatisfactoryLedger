namespace SatisfactoryLedger.World.Domain.Rails;

public enum RailDesignRiskKind
{
    NoExitSignal,
    SignalLoopsIntoItself,
    MixedEntrySignals,
    StationInAPathBlock,
    SignalOnNoTrack,
    DeadEnd,
    TrackEndsNotJoined,
    TwoWayTrackSignalledOneWay,
    JunctionGuardedByBlockSignals,
    PathSignalWhereABlockSignalWouldDo,
}
