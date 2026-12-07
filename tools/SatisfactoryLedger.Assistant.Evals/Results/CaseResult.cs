using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record CaseResult(
    string Name,
    string Story,
    JsonElement Facts,
    IReadOnlyList<AnswerResult> Answers,
    IReadOnlyDictionary<Check, double> PassRates,
    IReadOnlyList<Check> Flaky,
    string? PromptFingerprint = null)
{
    public static CaseResult Of(string name, string story, JsonElement facts, IReadOnlyList<AnswerResult> answers, string? promptFingerprint = null)
    {
        IReadOnlyDictionary<Check, double> rates = EvalRun.RatesOf(answers);
        return new CaseResult(name, story, facts, answers, rates, FlakyIn(rates), promptFingerprint);
    }

    public static IReadOnlyList<Check> FlakyIn(IReadOnlyDictionary<Check, double> rates) =>
        [.. rates.Where(rate => rate.Value is > 0 and < 1).Select(rate => rate.Key)];
}
