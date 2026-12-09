namespace SatisfactoryLedger.World.Domain.Pipes;

public enum DesignRiskKind
{
    PumpWithoutPower,

    PumpBuiltBackwards,

    ValveBuiltBackwards,

    BuffersInARow,

    SplitWithAnUnlimitedBranch,

    NearTheLimit,

    ShortOfHeadLift,

    BufferTooHighToFill,

    FullLineWithNoLoopBack,

    FeedPipeBelowTheInput,

    BufferOnAGasLine,

    SecondaryOutputNotAtTheBottom,

    SecondaryOutputFedBack,

    MachinesPastAHeapServedLast,

    PumpThatLiftsNothing,

    PumpOnAGasLine,
}
