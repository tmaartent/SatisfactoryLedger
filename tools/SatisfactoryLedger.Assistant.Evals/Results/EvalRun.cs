using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// One eval run (ADR-0035), as committed under evals/: every case explained <see cref="Repeats"/> times by one model with
/// one prompt, each answer graded by the checks, and the pass rate per check over all answers.
/// </summary>
/// <param name="PromptFingerprint">The explaining code's fingerprint of what the model reads for the cases.</param>
/// <param name="Proposals">The judge's proposals for the prompt or the facts' wording, added with its verdicts.</param>
internal sealed record EvalRun(
    string Feature,
    DateTimeOffset StartedAt,
    string Model,
    string PromptFingerprint,
    int Repeats,
    IReadOnlyList<CaseResult> Cases,
    IReadOnlyDictionary<Check, double> PassRates,
    IReadOnlyList<string>? Proposals = null)
{
    /// <summary>A run, its pass rates worked out from its cases' answers.</summary>
    public static EvalRun Of(DateTimeOffset startedAt, string model, string fingerprint, int repeats, IReadOnlyList<CaseResult> cases) =>
        new(EvalResults.ExplainAFinding, startedAt, model, fingerprint, repeats, cases, RatesOf([.. cases.SelectMany(result => result.Answers)]));

    /// <summary>
    /// The run graded anew by the current checks, without the model (--regrade): each answer's outcomes, and the pass
    /// rates and flaky checks that follow from them; the answers, latencies, judgements and all else stay as they were.
    /// </summary>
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

    /// <summary>The pass rate of every check over some answers, rounded as the results write it.</summary>
    public static IReadOnlyDictionary<Check, double> RatesOf(IReadOnlyList<AnswerResult> answers) =>
        ExplanationChecks.All.ToDictionary(
            check => check,
            check => answers.Count == 0 ? 0 : Math.Round((double)answers.Count(answer => answer.Checks.GetValueOrDefault(check)) / answers.Count, 4));
}
