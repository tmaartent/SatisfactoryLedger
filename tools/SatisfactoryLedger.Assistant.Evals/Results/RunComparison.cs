using System.Globalization;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// Keep or drop (ADR-0035): a run against the previous committed run, judged on the cases whose prompt changed only. A
/// case is **changed** when its fingerprint differs from the previous run's, when the previous run lacks it, or when
/// either run has no fingerprint for it (a run made before they were recorded): so against an older run every case is
/// changed. A change is kept when no changed case fell on any check; a case the change didn't touch can't fail it.
/// </summary>
/// <param name="Previous">The previous run's name, for the verdict.</param>
internal sealed record RunComparison(string Previous, IReadOnlyList<string> Changed, IReadOnlyList<Fall> Falls)
{
    /// <summary>A pass rate within this of the previous one hasn't fallen: the results round rates to four places.</summary>
    private const double Rounding = 1e-4;

    public bool Keep => Falls.Count == 0;

    public static RunComparison Of(string previousName, EvalRun previous, EvalRun current)
    {
        Dictionary<string, CaseResult> before = previous.Cases.ToDictionary(result => result.Name);
        List<string> changed = [];
        List<Fall> falls = [];
        foreach (CaseResult now in current.Cases)
        {
            CaseResult? then = before.GetValueOrDefault(now.Name);
            if (then is not null && now.PromptFingerprint is not null && then.PromptFingerprint == now.PromptFingerprint)
            {
                continue;
            }

            changed.Add(now.Name);
            if (then is null)
            {
                continue;
            }

            falls.AddRange(ExplanationChecks.All
                .Where(check => now.PassRates.GetValueOrDefault(check) < then.PassRates.GetValueOrDefault(check) - Rounding)
                .Select(check => new Fall(now.Name, check, then.PassRates[check], now.PassRates.GetValueOrDefault(check))));
        }

        return new RunComparison(previousName, changed, falls);
    }

    /// <summary>The runner's closing verdict: the changed cases, per check whether one of them fell, and keep or drop.</summary>
    public IReadOnlyList<string> Verdict()
    {
        if (Changed.Count == 0)
        {
            return [$"Against {Previous}, no case's prompt changed: nothing to keep or drop."];
        }

        return
        [
            $"Against {Previous}, the prompt changed for {Changed.Count} case(s): {string.Join(", ", Changed)}.",
            .. ExplanationChecks.All.Select(check => $"  {ExplanationChecks.NameOf(check)}: {FellIn(check)}"),
            Keep ? "Keep: no check fell in a case the change touched." : "Drop: a check fell in a case the change touched.",
        ];
    }

    private string FellIn(Check check)
    {
        List<Fall> fell = [.. Falls.Where(fall => fall.Check == check)];
        return fell.Count == 0
            ? "none fell"
            : "fell in " + string.Join(", ", fell.Select(fall => string.Create(CultureInfo.InvariantCulture, $"{fall.Case} ({fall.Before * 100:0}% to {fall.After * 100:0}%)")));
    }
}
