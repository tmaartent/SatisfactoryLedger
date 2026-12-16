namespace SatisfactoryLedger.World.Contracts.Rails;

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
