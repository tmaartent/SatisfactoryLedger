using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record AnswerResult(
    int Repeat,
    string Text,
    IReadOnlyList<long> LatencyMilliseconds,
    IReadOnlyDictionary<Check, bool> Checks,
    IReadOnlyDictionary<Check, string> Why,
    Judgement? Judgement = null)
{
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
