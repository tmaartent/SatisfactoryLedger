namespace SatisfactoryLedger.World.Domain.Pipes;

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
