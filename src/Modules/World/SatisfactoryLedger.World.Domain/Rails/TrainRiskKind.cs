namespace SatisfactoryLedger.World.Domain.Rails;

public enum TrainRiskKind
{
    NoPath,
    StationUnreachableWithSignals,
    InvalidLocomotivePlacement,
    WaitCycle,
    DoesNotFitAfterPathSignal,
    DoesNotFitInPassingLane,
    LongerThanItsPlatforms,
    TrainStationOnAThroughLine,
}
