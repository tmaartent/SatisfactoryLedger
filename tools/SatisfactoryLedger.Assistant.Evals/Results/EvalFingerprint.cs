using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Results;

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
