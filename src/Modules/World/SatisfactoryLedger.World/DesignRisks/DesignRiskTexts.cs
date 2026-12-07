using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>
/// Each kind of design risk as the player reads it (#133, owner 2026-12-07): a title, what the Pipeline Manual says in
/// one line, and its pages. The prototype's texts on #133 are the draft.
/// </summary>
internal static class DesignRiskTexts
{
    public static (string Title, string Summary, string Pages) Of(DesignRiskKind kind) => kind switch
    {
        DesignRiskKind.PumpWithoutPower => (
            "A pump without power",
            "An unpowered pump lifts nothing: past it, fluid reaches no higher than it already did.",
            "pp. 5, 7"),
        DesignRiskKind.PumpBuiltBackwards => (
            "A pump built backwards",
            "The pump pushes towards where the fluid comes from, not away from it.",
            "p. 7"),
        DesignRiskKind.ValveBuiltBackwards => (
            "A valve built backwards",
            "The valve points towards where the fluid comes from, so its limit works the wrong way.",
            "p. 10"),
        DesignRiskKind.BuffersInARow => (
            "Buffers in a row",
            "Fluid must pass through one buffer to reach the next. Put buffers side by side, not in a row.",
            "p. 9"),
        DesignRiskKind.SplitWithAnUnlimitedBranch => (
            "A split with an unlimited branch",
            "Where a pipe splits, a branch without a valve takes what it can and starves the branches with one; or the valves together let through less than is put in.",
            "p. 10"),
        DesignRiskKind.NearTheLimit => (
            "Near the limit",
            "Fluid gets over this pipe, but only just: a little higher and the flow stops.",
            "p. 5"),
        DesignRiskKind.BufferTooHighToFill => (
            "A buffer too high to fill",
            "What feeds it can't lift fluid to the buffer's top, so it never fills.",
            "p. 9"),
        DesignRiskKind.FullLineWithNoLoopBack => (
            "A full line with no loop back",
            "One pipe carries a full 600 m³/min to several machines and its end doesn't loop back, so the last machines get less. Join the end back to the start.",
            "pp. 11, 13"),
        DesignRiskKind.FeedPipeBelowTheInput => (
            "A feed pipe below the input",
            "The pipe dips more than 1 m below the machine's input, so fluid has to climb back up into it.",
            "p. 13"),
        DesignRiskKind.BufferOnAGasLine => (
            "A fluid buffer on a gas line",
            "The manual says not to put a fluid buffer on a gas line.",
            "p. 5"),
        DesignRiskKind.SecondaryOutputNotAtTheBottom => (
            "A secondary output not at the bottom",
            "Where a secondary output meets another source, it should come in lowest so it goes first. Higher it comes last; level it shares evenly. When it backs up, its machine stops.",
            "p. 16"),
        DesignRiskKind.SecondaryOutputFedBack => (
            "A secondary output fed back",
            "A machine's secondary output shares a line with another source, and together they put in more than is taken. When the secondary output backs up, its machine stops making its main product.",
            "p. 14"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A design risk without its text."),
    };
}
