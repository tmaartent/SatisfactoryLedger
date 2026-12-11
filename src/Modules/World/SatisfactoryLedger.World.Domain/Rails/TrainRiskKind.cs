namespace SatisfactoryLedger.World.Domain.Rails;

public enum TrainRiskKind
{
    NoPath,
    StationUnreachableWithSignals,
    InvalidLocomotivePlacement,
    WaitCycle,
    TooLongAfterPathSignal,
    PassingSidingTooShort,
    LongerThanItsPlatforms,
    TrainStationOnAThroughLine,
}
