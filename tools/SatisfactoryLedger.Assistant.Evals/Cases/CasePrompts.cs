using System.Text.Json;

using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// What a case gives the model, without one: its facts (the trace tool's answer) and the prompts the Assistant's own
/// explaining code makes of them, one per start.
/// </summary>
internal sealed record CasePrompts(JsonElement Facts, IReadOnlyList<IReadOnlyList<ChatMessage>> Prompts)
{
    public static async Task<CasePrompts> OfAsync(EvalCase evalCase, CancellationToken cancellationToken)
    {
        await using CaseTools tools = await CaseTools.StartAsync(evalCase.World(), cancellationToken);
        var recorder = new PromptRecorder();
        ExplanationResponse explanation = await new FindingExplainer(tools.Client).ExplainAsync(evalCase.Request, recorder, cancellationToken);
        return new CasePrompts(explanation.Facts.Answer, recorder.Prompts);
    }
}
