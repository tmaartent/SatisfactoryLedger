using System.Globalization;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record RunComparison(
    string Previous,
    IReadOnlyList<string> Changed,
    IReadOnlyList<string> Pooled,
    IReadOnlyList<PooledRate> Rates,
    IReadOnlyList<PooledRate>? Confirm = null,
    JudgedRates? Judged = null,
    bool PreviousJudged = false)
{
    public IReadOnlyList<PooledRate> Falls => [.. Rates.Where(rate => rate.Fell)];

    public IReadOnlyList<PooledRate> GatingFalls => Judged is null ? Falls : [.. Falls.Where(fall => fall.Check != Check.Cause)];

    public bool Keep => !Gated && (Judged?.Keeps ?? true);

    private bool Gated => GatingFalls.Any(fall => Confirm is null || FellAgain(fall.Check));

    public ConfirmRun? Recorded =>
        Confirm is null ? null : new ConfirmRun(Previous, Confirm.ToDictionary(rate => rate.Check, rate => rate.After));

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
        List<AnswerResult> then = AnswersOf(previous, pooled);
        IReadOnlyDictionary<Check, double> rates = EvalRun.RatesOf(then);
        IReadOnlyList<PooledRate>? confirm = current.Confirm is { } recorded && recorded.Against == previousName && ExplanationChecks.All.All(recorded.PassRates.ContainsKey)
            ? [.. ExplanationChecks.All.Select(check => new PooledRate(check, rates[check], recorded.PassRates[check]))]
            : null;
        return new RunComparison(
            previousName,
            changed,
            pooled,
            RatesOf(previous, current, pooled),
            pooled.Count == 0 ? null : confirm,
            JudgedRates.Of(then, AnswersOf(current, pooled)),
            JudgedRates.AllJudged(then));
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

        return
        [
            $"{changed} Pooled over {Pooled.Count} case(s), then and now{(Confirm is null ? "" : ", and in the confirm run")}{(Judged is null ? "" : ", judged in both runs")}:",
            .. Rates.Select(rate => $"  {ExplanationChecks.NameOf(rate.Check)}: {Percent(rate.Before)} to {Percent(rate.After)}{FellMark(rate)}{ConfirmOf(rate.Check)}"),
            .. Judged is { } judged
                ? (string[])[JudgedLine("faithful", judged.Faithful), JudgedLine("next step follows", judged.NextStepFollows)]
                : [],
            Judged is null ? CodeChecksVerdict() : JudgedVerdict(Judged),
            .. Judged is null && PreviousJudged
                ? (string[])["The previous run is judged: judge the changed cases in this run, then take the verdict again with --verdict."]
                : [],
        ];
    }

    private string CodeChecksVerdict() => (Keep, Confirm) switch
    {
        (true, null) => "Keep: no check's pooled rate fell.",
        (true, _) => "Keep: a check's pooled rate fell, but not again in the confirm run.",
        (false, null) => "Drop: a check's pooled rate fell.",
        (false, _) => "Drop: a check's pooled rate fell, and fell again in the confirm run.",
    };

    private string JudgedVerdict(JudgedRates judged)
    {
        string others = GatingFalls.Count == 0
            ? "no other check's pooled rate fell"
            : "a check other than cause fell, but not again in the confirm run";
        return (Gated, judged.Faithful.Rose, judged.NextStepFollows.Fell) switch
        {
            (true, _, _) => $"Drop, on the judgements: a check other than cause fell{(Confirm is null ? "" : ", and fell again in the confirm run")}.",
            (_, false, _) => "Drop, on the judgements: faithful didn't rise.",
            (_, _, true) => "Drop, on the judgements: next step follows fell.",
            _ => $"Keep, on the judgements: faithful rose, next step follows didn't fall, and {others}.",
        };
    }

    private bool FellAgain(Check check) => Confirm?.Any(rate => rate.Check == check && rate.Fell) ?? false;

    private string ConfirmOf(Check check) =>
        Confirm?.FirstOrDefault(rate => rate.Check == check) is { } rate ? $", confirm {Percent(rate.After)}{FellMark(rate)}" : "";

    private string FellMark(PooledRate rate) =>
        !rate.Fell ? "" : Judged is not null && rate.Check == Check.Cause ? " (fell, gives way to faithful)" : " (fell)";

    private static string JudgedLine(string name, JudgedRate rate) =>
        $"  {name}: {Percent(rate.Before)} to {Percent(rate.After)}{(rate.Rose ? " (rose)" : rate.Fell ? " (fell)" : "")}";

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
