using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Cases;

/// <summary>
/// The cases are what they claim (ADR-0035): each world's trace, through the real MCP server and the Assistant's own
/// explaining code, gives the starts the case expects. A model isn't asked: a fixed answer stands in for it.
/// </summary>
public class EvalCasesTests
{
    public static TheoryData<string> Names => [.. EvalCases.All.Select(evalCase => evalCase.Name)];

    private static async Task<ExplanationResponse> ExplainAsync(EvalCase evalCase)
    {
        await using CaseTools tools = await CaseTools.StartAsync(evalCase.World(), TestContext.Current.CancellationToken);
        return await new FindingExplainer(tools.Client).ExplainAsync(evalCase.Request, new FixedChatClient(), TestContext.Current.CancellationToken);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Each_case_s_trace_gives_the_starts_it_expects(string name)
    {
        EvalCase evalCase = EvalCases.Named(name);

        ExplanationResponse explanation = await ExplainAsync(evalCase);

        Assert.Equal(
            evalCase.Expected,
            explanation.Facts.Answer.GetProperty("starts").EnumerateArray()
                .Select(start => new ExpectedStart(start.GetProperty("causeTerm").GetString()!, start.GetProperty("item").GetString()!)));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task A_case_s_facts_name_every_building_recipe_and_item_as_the_game_does(string name)
    {
        ExplanationResponse explanation = await ExplainAsync(EvalCases.Named(name));

        Assert.DoesNotContain("_C\"", JsonSerializer.Serialize(explanation.Facts.Answer), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_cause_term_has_a_predictable_case_of_its_own()
    {
        List<EvalCase> predictable = [.. EvalCases.All.Where(evalCase => !evalCase.Advanced)];

        Assert.All(predictable, evalCase => Assert.Single(evalCase.Expected));
        Assert.Equal(
            PlainWords.FromGlossary().Terms.Order(StringComparer.Ordinal),
            predictable.Select(evalCase => evalCase.Expected[0].CauseTerm).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Each_case_has_a_name_of_its_own()
    {
        Assert.Equal(EvalCases.All.Count, EvalCases.All.Select(evalCase => evalCase.Name).Distinct(StringComparer.Ordinal).Count());
    }
}
