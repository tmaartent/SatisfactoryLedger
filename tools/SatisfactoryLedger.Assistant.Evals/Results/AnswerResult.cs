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
    Judgement? Judgement = null);
