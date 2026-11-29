using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// A case in a run: what it is about, the facts the answers stand on (the trace tool's answer), each answer, the case's
/// pass rate per check, the checks it passes only in some repeats (those make it **flaky**), and the fingerprint of the
/// prompts its model read.
/// </summary>
/// <param name="PromptFingerprint">
/// The case's own fingerprint (<see cref="EvalFingerprint.OfCaseAsync"/>), which tells the comparison with the previous
/// run whether a change touched the case; none in a run made before it was recorded.
/// </param>
internal sealed record CaseResult(
    string Name,
    string Story,
    JsonElement Facts,
    IReadOnlyList<AnswerResult> Answers,
    IReadOnlyDictionary<Check, double> PassRates,
    IReadOnlyList<Check> Flaky,
    string? PromptFingerprint = null)
{
    /// <summary>A case's result, its pass rates and flaky checks worked out from its answers.</summary>
    public static CaseResult Of(string name, string story, JsonElement facts, IReadOnlyList<AnswerResult> answers, string? promptFingerprint = null)
    {
        IReadOnlyDictionary<Check, double> rates = EvalRun.RatesOf(answers);
        return new CaseResult(name, story, facts, answers, rates, FlakyIn(rates), promptFingerprint);
    }

    /// <summary>The checks passed in some repeats but not all.</summary>
    public static IReadOnlyList<Check> FlakyIn(IReadOnlyDictionary<Check, double> rates) =>
        [.. rates.Where(rate => rate.Value is > 0 and < 1).Select(rate => rate.Key)];
}
