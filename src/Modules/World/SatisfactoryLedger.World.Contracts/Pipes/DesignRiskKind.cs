namespace SatisfactoryLedger.World.Contracts.Pipes;

public enum DesignRiskKind
{
    ShortOfHeadLift,
    PumpWithoutPower,
    PumpBuiltBackwards,
    NearTheLimit,
    SecondaryOutputNotAtTheBottom,
    SecondaryOutputFedBack,
    ValveBuiltBackwards,
    SplitWithAnUnlimitedBranch,
    FullLineWithNoLoopBack,
    FeedPipeBelowTheInput,
    MachinesPastAHeapServedLast,
    BufferTooHighToFill,
    BuffersInARow,
    BufferOnAGasLine,
    PumpThatLiftsNothing,
    PumpOnAGasLine,
}
