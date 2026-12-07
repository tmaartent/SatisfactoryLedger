using System.Globalization;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record RunComparison(
    string Previous,
    IReadOnlyList<string> Changed,
    IReadOnlyList<string> Pooled,
    IReadOnlyList<PooledRate> Rates,
    IReadOnlyList<PooledRate>? Confirm = null)
{
    public IReadOnlyList<PooledRate> Falls => [.. Rates.Where(rate => rate.Fell)];

    public bool Keep => Falls.Count == 0 || (Confirm is not null && !Falls.Any(fall => FellAgain(fall.Check)));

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
