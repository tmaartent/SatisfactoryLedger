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
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A design risk without its text."),
    };
}
