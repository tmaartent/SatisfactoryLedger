using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// A case in a run: what it is about, the facts the answers stand on (the trace tool's answer), each answer, the case's
/// pass rate per check, and the checks it passes only in some repeats: those make it **flaky**.
/// </summary>
internal sealed record CaseResult(
    string Name,
    string Story,
    JsonElement Facts,
    IReadOnlyList<AnswerResult> Answers,
    IReadOnlyDictionary<Check, double> PassRates,
    IReadOnlyList<Check> Flaky)
{
    /// <summary>A case's result, its pass rates and flaky checks worked out from its answers.</summary>
    public static CaseResult Of(string name, string story, JsonElement facts, IReadOnlyList<AnswerResult> answers)
    {
        IReadOnlyDictionary<Check, double> rates = EvalRun.RatesOf(answers);
        return new CaseResult(name, story, facts, answers, rates, FlakyIn(rates));
    }

    /// <summary>The checks passed in some repeats but not all.</summary>
    public static IReadOnlyList<Check> FlakyIn(IReadOnlyDictionary<Check, double> rates) =>
        [.. rates.Where(rate => rate.Value is > 0 and < 1).Select(rate => rate.Key)];
}
