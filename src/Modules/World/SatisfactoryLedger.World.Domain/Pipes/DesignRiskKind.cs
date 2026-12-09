namespace SatisfactoryLedger.World.Domain.Pipes;

public enum DesignRiskKind
{
    PumpWithoutPower,

    PumpBuiltBackwards,

    ValveBuiltBackwards,

    BuffersInARow,

    SplitWithAnUnlimitedBranch,

    NearTheLimit,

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
