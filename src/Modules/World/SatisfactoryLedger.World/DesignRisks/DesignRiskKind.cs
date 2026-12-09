namespace SatisfactoryLedger.World.DesignRisks;

internal enum DesignRiskKind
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
}
