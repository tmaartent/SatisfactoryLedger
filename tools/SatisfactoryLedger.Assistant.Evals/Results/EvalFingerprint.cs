using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// The fingerprints a run records (ADR-0035), hashed by the Assistant's explaining code:
/// <list type="bullet">
/// <item>the run's, which the guardrail compares: of every prompt the model reads for the cases, in their order. A run of
/// one case still records the fingerprint of all;</item>
/// <item>each case's own, of the prompts that case's model reads, which the comparison with the previous run reads to
/// tell the cases a change touched.</item>
/// </list>
/// </summary>
internal static class EvalFingerprint
{
    public static async Task<string> OfAsync(IEnumerable<EvalCase> cases, CancellationToken cancellationToken)
    {
        List<IReadOnlyList<ChatMessage>> prompts = [];
        foreach (EvalCase evalCase in cases)
        {
            prompts.AddRange((await CasePrompts.OfAsync(evalCase, cancellationToken)).Prompts);
        }

        return ExplanationPrompt.FingerprintOf(prompts);
    }

    public static Task<string> OfCaseAsync(EvalCase evalCase, CancellationToken cancellationToken) => OfAsync([evalCase], cancellationToken);
}
