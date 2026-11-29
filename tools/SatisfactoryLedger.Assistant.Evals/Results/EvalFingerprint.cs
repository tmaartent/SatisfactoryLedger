using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// The fingerprint a run records and the guardrail compares (ADR-0035): of every prompt the model reads for the cases,
/// in their order, hashed by the Assistant's explaining code. A run of one case still records the fingerprint of all.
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
}
