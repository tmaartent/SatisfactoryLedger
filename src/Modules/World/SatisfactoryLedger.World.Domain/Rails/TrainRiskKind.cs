namespace SatisfactoryLedger.World.Domain.Rails;

public enum TrainRiskKind
{
    NoPath,
    StationUnreachableWithSignals,
    InvalidLocomotivePlacement,
    TooLongAfterPathSignal,
    PassingSidingTooShort,
}
