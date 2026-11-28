namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// One eval run (ADR-0035), as committed under evals/: every case explained <see cref="Repeats"/> times by one model with
/// one prompt, each answer graded by the checks, and the pass rate per check over all answers.
/// </summary>
/// <param name="PromptFingerprint">The explaining code's fingerprint of the prompt it ran with.</param>
/// <param name="Proposals">The judge's proposals for the prompt or the facts' wording, added with its verdicts.</param>
internal sealed record EvalRun(
    string Feature,
    DateTimeOffset StartedAt,
    string Model,
    string PromptFingerprint,
    int Repeats,
    IReadOnlyList<CaseResult> Cases,
    IReadOnlyDictionary<string, double> PassRates,
    IReadOnlyList<string>? Proposals = null)
{
    /// <summary>The pass rate per check over all the answers, rounded as the results write it.</summary>
    public static IReadOnlyDictionary<string, double> RatesOf(IReadOnlyList<CaseResult> cases, IEnumerable<string> checks)
    {
        List<AnswerResult> answers = [.. cases.SelectMany(result => result.Answers)];
        return checks.ToDictionary(
            check => check,
            check => answers.Count == 0 ? 0 : Math.Round((double)answers.Count(answer => answer.Checks.GetValueOrDefault(check)) / answers.Count, 4),
            StringComparer.Ordinal);
    }
}
