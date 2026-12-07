using System.Text.Json;

using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.LedgerTools;

namespace SatisfactoryLedger.Assistant.Explaining;

internal sealed class FindingExplainer(LedgerToolsClient tools)
{
    private const float Temperature = 0.2f;

    private const int MaxOutputTokens = 250;

    public async Task<ExplanationResponse> ExplainAsync(ExplanationRequest request, IChatClient model, CancellationToken cancellationToken)
    {
        string tool = request.Limit == HeldBack.Starved ? "trace_upstream" : "trace_downstream";
        Dictionary<string, object?> arguments = new(StringComparer.Ordinal)
        {
            ["building"] = request.Building,
            ["snapshotId"] = request.SnapshotId,
        };
        if (request.Recipe is not null)
        {
            arguments["recipe"] = request.Recipe;
        }

        ToolCall facts = await tools.CallAsync(tool, arguments, cancellationToken);
        var factsResponse = new FactsResponse(facts.Tool, facts.Arguments, facts.Answer);

        if (facts.Answer.GetProperty("traced").GetInt32() == 0 && facts.Answer.TryGetProperty("note", out JsonElement traceAnswersItself))
        {
            return new ExplanationResponse(traceAnswersItself.GetString()!, null, factsResponse, []);
        }

        bool aModelGivenNoCauseWouldMakeOneUp = facts.Answer.GetProperty("starts").GetArrayLength() == 0;
        if (aModelGivenNoCauseWouldMakeOneUp)
        {
            return new ExplanationResponse(
                "The ledger traced these machines but found no start for what holds them back, so there's nothing to explain yet.",
                null,
                factsResponse,
                []);
        }

        List<string> oneParagraphPerStart = [];
        string? modelId = null;
        for (int start = 0; start < facts.Answer.GetProperty("starts").GetArrayLength(); start++)
        {
            ChatResponse response = await model.GetResponseAsync(
                ExplanationPrompt.For(request.Limit, facts, start),
                new ChatOptions { Temperature = Temperature, MaxOutputTokens = MaxOutputTokens },
                cancellationToken);
            oneParagraphPerStart.Add(response.Text.Trim());
            modelId ??= response.ModelId;
        }

        string text = string.Join("\n\n", oneParagraphPerStart);
        modelId ??= model.GetService<ChatClientMetadata>()?.DefaultModelId;
        return new ExplanationResponse(text, modelId, factsResponse, NumberCheck.Unsupported(text, facts.Answer));
    }
}
