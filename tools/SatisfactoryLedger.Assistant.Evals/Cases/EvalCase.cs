using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// A finding with a known answer (ADR-0035): a world, the machines to explain by their class names, what holds them
/// back, and the starts their trace is expected to give, in the trace's order.
/// </summary>
/// <param name="Name">How the results name the case: short, and never changed once a run has it.</param>
/// <param name="Advanced">From a stored test world rather than a small world built in code.</param>
internal sealed record EvalCase(
    string Name,
    string Story,
    Func<CaseWorld> World,
    string Building,
    string? Recipe,
    HeldBack Limit,
    IReadOnlyList<ExpectedStart> Expected,
    bool Advanced = false)
{
    /// <summary>The request the Assistant gets for it, as the web app would send it.</summary>
    public ExplanationRequest Request => new(CaseLedger.SnapshotId, Building, Recipe, Limit, null);
}
