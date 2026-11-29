using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Cases;

/// <summary>
/// The cases are what they claim (ADR-0035): each world's trace, through the real MCP server and the Assistant's own
/// explaining code, gives the starts the case expects. A model isn't asked: a fixed answer stands in for it (<see cref="PromptRecorder"/>).
/// </summary>
public class EvalCasesTests
{
    public static TheoryData<string> Names => [.. EvalCases.All.Select(evalCase => evalCase.Name)];

    private static async Task<JsonElement> FactsAsync(EvalCase evalCase) =>
        (await CasePrompts.OfAsync(evalCase, TestContext.Current.CancellationToken)).Facts;

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Each_case_s_trace_gives_the_starts_it_expects(string name)
    {
        EvalCase evalCase = EvalCases.Named(name);

        JsonElement facts = await FactsAsync(evalCase);

        Assert.Equal(
            evalCase.Expected,
            facts.GetProperty("starts").EnumerateArray()
                .Select(start => new ExpectedStart(start.GetProperty("causeTerm").GetString()!, start.GetProperty("item").GetString()!)));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task A_case_s_facts_name_every_building_recipe_and_item_as_the_game_does(string name)
    {
        JsonElement facts = await FactsAsync(EvalCases.Named(name));

        Assert.DoesNotContain("_C\"", JsonSerializer.Serialize(facts), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_cause_term_has_a_predictable_case_of_its_own()
    {
        List<EvalCase> oneStart = [.. EvalCases.All.Where(evalCase => !evalCase.Advanced && evalCase.Expected.Count == 1)];

        Assert.Equal(
            PlainWords.FromGlossary().Terms.Order(StringComparer.Ordinal),
            oneStart.Select(evalCase => evalCase.Expected[0].CauseTerm).Order(StringComparer.Ordinal));
    }

    /// <summary>Step 65's lessons, one start picked out of several and causes merged, need a finding with more than one start.</summary>
    [Fact]
    public void A_predictable_case_traces_one_finding_to_two_starts_with_causes_of_their_own()
    {
        EvalCase evalCase = Assert.Single(EvalCases.All, evalCase => !evalCase.Advanced && evalCase.Expected.Count > 1);

        Assert.Equal(2, evalCase.Expected.Count);
        Assert.NotEqual(evalCase.Expected[0].CauseTerm, evalCase.Expected[1].CauseTerm);
        Assert.NotEqual(evalCase.Expected[0].Item, evalCase.Expected[1].Item);
    }

    [Fact]
    public void Each_case_has_a_name_of_its_own()
    {
        Assert.Equal(EvalCases.All.Count, EvalCases.All.Select(evalCase => evalCase.Name).Distinct(StringComparer.Ordinal).Count());
    }
}
