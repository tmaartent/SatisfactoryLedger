using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// One answer of a run: the explanation, whether it passed each check and why not, how long each model call took (one
/// per start), and the judge's verdict once it has read it.
/// </summary>
internal sealed record AnswerResult(
    int Repeat,
    string Text,
    IReadOnlyList<long> LatencyMilliseconds,
    IReadOnlyDictionary<Check, bool> Checks,
    IReadOnlyDictionary<Check, string> Why,
    Judgement? Judgement = null)
{
    /// <summary>An answer graded by the checks on the facts it stands on.</summary>
    public static AnswerResult Graded(int repeat, string text, IReadOnlyList<long> latencyMilliseconds, JsonElement facts, PlainWords words, Judgement? judgement = null)
    {
        IReadOnlyList<CheckOutcome> outcomes = ExplanationChecks.Grade(text, facts, words);
        return new AnswerResult(
            repeat,
            text,
            latencyMilliseconds,
            outcomes.ToDictionary(outcome => outcome.Check, outcome => outcome.Passed),
            outcomes.Where(outcome => outcome.Why is not null).ToDictionary(outcome => outcome.Check, outcome => outcome.Why!),
            judgement);
    }
}
