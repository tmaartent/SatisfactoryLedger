using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record EvalRun(
    string Feature,
    DateTimeOffset StartedAt,
    string Model,
    string PromptFingerprint,
    int Repeats,
    IReadOnlyList<CaseResult> Cases,
    IReadOnlyDictionary<Check, double> PassRates,
    IReadOnlyList<string>? Proposals = null,
    ConfirmRun? Confirm = null)
{
    internal const double RateRounding = 1e-4;

    private const int RateDecimals = 4;

    public static EvalRun Of(DateTimeOffset startedAt, string model, string fingerprint, int repeats, IReadOnlyList<CaseResult> cases) =>
        new(EvalResults.ExplainAFinding, startedAt, model, fingerprint, repeats, cases, RatesOf([.. cases.SelectMany(result => result.Answers)]));

    public EvalRun Regraded(PlainWords words)
    {
        List<CaseResult> cases =
        [
            .. Cases.Select(result => CaseResult.Of(
                result.Name,
                result.Story,
                result.Facts,
                [.. result.Answers.Select(answer => AnswerResult.Graded(answer.Repeat, answer.Text, answer.LatencyMilliseconds, result.Facts, words, answer.Judgement))],
                result.PromptFingerprint)),
        ];
        return this with { Cases = cases, PassRates = RatesOf([.. cases.SelectMany(result => result.Answers)]) };
    }

    public static IReadOnlyDictionary<Check, double> RatesOf(IReadOnlyList<AnswerResult> answers) =>
        ExplanationChecks.All.ToDictionary(
            check => check,
            check => answers.Count == 0 ? 0 : Math.Round((double)answers.Count(answer => answer.Checks.GetValueOrDefault(check)) / answers.Count, RateDecimals));
}
