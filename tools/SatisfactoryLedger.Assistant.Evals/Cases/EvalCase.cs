using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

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
    public ExplanationRequest Request => new(CaseLedger.SnapshotId, Building, Recipe, Limit, null);
}
