using System.Globalization;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// Keep or drop (ADR-0035): a run against the previous committed run, judged on the cases whose prompt changed only. A
/// case is **changed** when its fingerprint differs from the previous run's, when the previous run lacks it, or when
/// either run has no fingerprint for it (a run made before they were recorded): so against an older run every case is
/// changed. The changed cases the previous run has are **pooled**: per check, the pass rate over all their answers is
/// compared with the previous run's over the same cases. A case the change didn't touch can't fail it. When a pooled
/// rate fell, the pooled cases are run once more, a **confirm run**, and the change is dropped only if a check that fell
/// falls in the confirm run too.
/// </summary>
/// <param name="Previous">The previous run's name, for the verdict.</param>
/// <param name="Changed">The cases of this run whose prompt changed, in this run's order; the verdict names them.</param>
/// <param name="Pooled">The changed cases the previous run has, whose answers the rates pool.</param>
/// <param name="Rates">Per check, the pooled rate in the previous run and in this one; none when nothing is pooled.</param>
/// <param name="Confirm">Per check, the pooled rate in the previous run and in the confirm run; none when none was made.</param>
internal sealed record RunComparison(
    string Previous,
    IReadOnlyList<string> Changed,
    IReadOnlyList<string> Pooled,
    IReadOnlyList<PooledRate> Rates,
    IReadOnlyList<PooledRate>? Confirm = null)
{
    /// <summary>The checks whose pooled rate fell.</summary>
    public IReadOnlyList<PooledRate> Falls => [.. Rates.Where(rate => rate.Fell)];

    /// <summary>Kept when no pooled rate fell, or when none that fell fell again in the confirm run.</summary>
    public bool Keep => Falls.Count == 0 || (Confirm is not null && !Falls.Any(fall => FellAgain(fall.Check)));

    /// <summary>The comparison alone, without a confirm run.</summary>
    public static RunComparison Of(string previousName, EvalRun previous, EvalRun current)
    {
        Dictionary<string, CaseResult> before = previous.Cases.ToDictionary(result => result.Name);
        List<string> changed =
        [
            .. current.Cases
                .Where(now => before.GetValueOrDefault(now.Name) is not { } then || now.PromptFingerprint is null || then.PromptFingerprint != now.PromptFingerprint)
                .Select(now => now.Name),
        ];
        List<string> pooled = [.. changed.Where(before.ContainsKey)];
        return new RunComparison(previousName, changed, pooled, RatesOf(previous, current, pooled));
    }

    /// <summary>
    /// Keep or drop: the comparison, and when a pooled rate fell, a confirm run of the pooled cases from
    /// <paramref name="rerun"/>, judged against the previous run on the same cases. With no fall, no confirm run is made.
    /// </summary>
    public static async Task<RunComparison> JudgeAsync(string previousName, EvalRun previous, EvalRun current, Func<IReadOnlyList<string>, Task<EvalRun>> rerun)
    {
        RunComparison comparison = Of(previousName, previous, current);
        if (comparison.Falls.Count == 0)
        {
            return comparison;
        }

        EvalRun confirm = await rerun(comparison.Pooled);
        return comparison with { Confirm = RatesOf(previous, confirm, comparison.Pooled) };
    }

    /// <summary>The runner's closing verdict: the changed cases, per check the pooled rates, and keep or drop.</summary>
    public IReadOnlyList<string> Verdict()
    {
        if (Changed.Count == 0)
        {
            return [$"Against {Previous}, no case's prompt changed: nothing to keep or drop."];
        }

        string changed = $"Against {Previous}, the prompt changed for {Changed.Count} case(s): {string.Join(", ", Changed)}.";
        if (Pooled.Count == 0)
        {
            return [$"{changed} None of them is in it: nothing to compare, so keep."];
        }

        string last = (Keep, Confirm) switch
        {
            (true, null) => "Keep: no check's pooled rate fell.",
            (true, _) => "Keep: a check's pooled rate fell, but not again in the confirm run.",
            (false, null) => "Drop: a check's pooled rate fell.",
            (false, _) => "Drop: a check's pooled rate fell, and fell again in the confirm run.",
        };
        return
        [
            $"{changed} Pooled over {Pooled.Count} case(s), then and now{(Confirm is null ? "" : ", and in the confirm run")}:",
            .. Rates.Select(rate => $"  {ExplanationChecks.NameOf(rate.Check)}: {Percent(rate.Before)} to {Percent(rate.After)}{FellMark(rate)}{ConfirmOf(rate.Check)}"),
            last,
        ];
    }

    private bool FellAgain(Check check) => Confirm?.Any(rate => rate.Check == check && rate.Fell) ?? false;

    private string ConfirmOf(Check check) =>
        Confirm?.FirstOrDefault(rate => rate.Check == check) is { } rate ? $", confirm {Percent(rate.After)}{FellMark(rate)}" : "";

    private static string FellMark(PooledRate rate) => rate.Fell ? " (fell)" : "";

    private static string Percent(double rate) => string.Create(CultureInfo.InvariantCulture, $"{rate * 100:0}%");

    /// <summary>Per check, the pass rate over the answers of the cases named, in the previous run and in another.</summary>
    private static List<PooledRate> RatesOf(EvalRun previous, EvalRun other, IReadOnlyList<string> pooled)
    {
        if (pooled.Count == 0)
        {
            return [];
        }

        IReadOnlyDictionary<Check, double> before = EvalRun.RatesOf(AnswersOf(previous, pooled));
        IReadOnlyDictionary<Check, double> after = EvalRun.RatesOf(AnswersOf(other, pooled));
        return [.. ExplanationChecks.All.Select(check => new PooledRate(check, before[check], after[check]))];
    }

    private static List<AnswerResult> AnswersOf(EvalRun run, IReadOnlyList<string> cases) =>
        [.. run.Cases.Where(result => cases.Contains(result.Name)).SelectMany(result => result.Answers)];
}
