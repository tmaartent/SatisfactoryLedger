namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A pattern in a pipe network the Pipeline Manual says will fail (#133).</summary>
public enum DesignRiskKind
{
    /// <summary>A pump with no power line (pp. 5, 7).</summary>
    PumpWithoutPower,

    /// <summary>A pump that pushes towards where the fluid comes from (p. 7).</summary>
    PumpBuiltBackwards,

    /// <summary>A valve that points towards where the fluid comes from (p. 10).</summary>
    ValveBuiltBackwards,

    /// <summary>Fluid must pass through one fluid buffer to reach another (p. 9).</summary>
    BuffersInARow,

    /// <summary>A junction's branches fluid leaves by: some with a valve and some without, or all with a limit that together let less through than is put in (p. 10).</summary>
    SplitWithAnUnlimitedBranch,

    /// <summary>A pipe whose top is above the reach at the design head lift but within the max (p. 5).</summary>
    NearTheLimit,

    /// <summary>A fluid buffer whose top is above the reach at it at the max head lift (p. 9).</summary>
    BufferTooHighToFill,

    /// <summary>A network without a loop, fed a full Mk.2 (600 m³/min) into two or more inputs through one trunk (pp. 11, 13).</summary>
    FullLineWithNoLoopBack,

    /// <summary>An input whose own pipe dips more than 1 m below its end at the machine (p. 13).</summary>
    FeedPipeBelowTheInput,

    /// <summary>A fluid buffer on a network that carries a gas (p. 5).</summary>
    BufferOnAGasLine,

    /// <summary>At the junction its pipe first reaches, a secondary output comes in level with or higher than another source of the same liquid (VIP, p. 16).</summary>
    SecondaryOutputNotAtTheBottom,

    /// <summary>A secondary output shares a network with another source of its fluid, together putting in more than is taken, and not every secondary output comes in at the bottom (p. 14).</summary>
    SecondaryOutputFedBack,
}
