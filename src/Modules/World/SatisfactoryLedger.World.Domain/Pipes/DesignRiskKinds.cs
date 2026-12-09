namespace SatisfactoryLedger.World.Domain.Pipes;

public static class DesignRiskKinds
{
    private const KnownPipeFacts FactsWithAReason = KnownPipeFacts.PumpDirection | KnownPipeFacts.PumpPowerAndValveDirection | KnownPipeFacts.Gases;

    private static readonly (KnownPipeFacts Fact, string Question)[] WhatEachFactAnswers =
    [
        (KnownPipeFacts.PumpDirection, "which way its pumps push"),
        (KnownPipeFacts.PumpPowerAndValveDirection, "which pumps have power or which way its valves point"),
        (KnownPipeFacts.Gases, "which fluids are gases"),
    ];

    public static DesignRiskKindRow Of(DesignRiskKind kind) => kind switch
    {
        DesignRiskKind.PumpWithoutPower => new(
            KnownPipeFacts.PumpPowerAndValveDirection | KnownPipeFacts.Gases,
            "A pump without power",
            "An unpowered pump lifts nothing: past it, fluid reaches no higher than it already did.",
            "pp. 5, 7"),
        DesignRiskKind.PumpBuiltBackwards => new(
            KnownPipeFacts.PumpDirection,
            "A pump built backwards",
            "The pump pushes towards where the fluid comes from, not away from it.",
            "p. 7"),
        DesignRiskKind.ValveBuiltBackwards => new(
            KnownPipeFacts.PumpPowerAndValveDirection,
            "A valve built backwards",
            "The valve points towards where the fluid comes from, so its limit works the wrong way.",
            "p. 10"),
        DesignRiskKind.BuffersInARow => new(
            KnownPipeFacts.Gases,
            "Buffers in a row",
            "Fluid must pass through one buffer to reach the next. Put buffers side by side, not in a row.",
            "p. 9"),
        DesignRiskKind.SplitWithAnUnlimitedBranch => new(
            KnownPipeFacts.PumpPowerAndValveDirection,
            "A split with an unlimited branch",
            "Where a pipe splits, a branch without a valve takes what it can and starves the branches with one; or the valves together let through less than is put in.",
            "p. 10"),
        DesignRiskKind.NearTheLimit => new(
            KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases,
            "Near the limit",
            "Fluid gets over this pipe, but only just: a little higher and the flow stops.",
            "p. 5"),
        DesignRiskKind.ShortOfHeadLift => new(
            KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases,
            "Short of head lift",
            "Fluid can't get over this pipe: its top is above where the fluid's push runs out.",
            "p. 5"),
        DesignRiskKind.BufferTooHighToFill => new(
            KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases,
            "A buffer too high to fill",
            "What feeds it can't lift fluid to the buffer's top, so it never fills.",
            "p. 9"),
        DesignRiskKind.FullLineWithNoLoopBack => new(
            KnownPipeFacts.Gases,
            "A full line with no loop back",
            "One pipe carries a full 600 m³/min to several machines and its end doesn't loop back, so the last machines get less. Join the end back to the start.",
            "pp. 11, 13"),
        DesignRiskKind.FeedPipeBelowTheInput => new(
            KnownPipeFacts.Gases,
            "A feed pipe below the input",
            "The feed line to machines at one height runs more than 1 m below their inputs, so fluid has to climb back up into them.",
            "p. 13"),
        DesignRiskKind.BufferOnAGasLine => new(
            KnownPipeFacts.Gases,
            "A fluid buffer on a gas line",
            "The manual says not to put a fluid buffer on a gas line.",
            "p. 5"),
        DesignRiskKind.SecondaryOutputNotAtTheBottom => new(
            KnownPipeFacts.Gases,
            "A secondary output not at the bottom",
            "Where a secondary output meets another source, it should come in lowest so it goes first. Higher it comes last; level it shares evenly. When it backs up, its machine stops.",
            "p. 16"),
        DesignRiskKind.SecondaryOutputFedBack => new(
            KnownPipeFacts.Gases,
            "A secondary output fed back",
            "A machine's secondary output shares a line with another source, and together they put in more than is taken. When the secondary output backs up, its machine stops making its main product.",
            "p. 14"),
        DesignRiskKind.MachinesPastAHeapServedLast => new(
            KnownPipeFacts.Gases,
            "Machines past a heap are served last",
            "A branch that climbs over a heap and comes back down is served after a branch that stays lower: when the supply runs short, its machines get what's left. "
            + "Built on purpose, as the manual's \"Overflow Junction\" with \"a heap about 8 m tall\", that's a priority circuit; a lower heap gives the same priority by accident.",
            "p. 17"),
        DesignRiskKind.PumpThatLiftsNothing => new(
            KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases,
            "A pump that lifts nothing",
            "Pumps don't add flow, and head lift doesn't stack: without this pump the fluid still reaches every pipe past it. A valve stops backflow without power.",
            "p. 7"),
        DesignRiskKind.PumpOnAGasLine => new(
            KnownPipeFacts.Gases,
            "A pump on a gas line",
            "Gas has no head lift, so a pump on it does nothing but draw power.",
            "p. 5"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A design risk kind without its row."),
    };

    public static string NotCheckedBecause(KnownPipeFacts missing)
    {
        if (missing == KnownPipeFacts.None || (missing & ~FactsWithAReason) != KnownPipeFacts.None)
        {
            throw new ArgumentOutOfRangeException(nameof(missing), missing, "A missing fact without its reason.");
        }

        IEnumerable<string> unanswered = WhatEachFactAnswers.Where(fact => missing.HasFlag(fact.Fact)).Select(fact => fact.Question);
        return $"The snapshot doesn't say {string.Join(", nor ", unanswered)}: import the save again to check this.";
    }
}
