using System.Reflection;

using SatisfactoryLedger.Assistant.Explaining;
using SatisfactoryLedger.Mcp.Answers;

namespace SatisfactoryLedger.Assistant.Tests;

public class CauseGlossaryTests
{
    /// <summary>Every cause term the MCP server's trace tools can answer with: TraceCauses' constants.</summary>
    public static TheoryData<string> TraceCauseTerms() =>
        [.. typeof(TraceCauses).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)];

    [Theory]
    [MemberData(nameof(TraceCauseTerms))]
    public void Every_cause_the_trace_tools_answer_with_has_a_meaning_in_the_glossary_to_quote(string term)
    {
        Assert.False(string.IsNullOrWhiteSpace(CauseGlossary.Embedded.DefinitionOf(term)), $"The glossary doesn't define '{term}'.");
        Assert.Contains(term, CauseGlossary.Embedded.Upstream.Concat(CauseGlossary.Embedded.Downstream));
    }

    [Fact]
    public void A_cause_listed_without_a_meaning_cannot_be_quoted()
    {
        CauseGlossary glossary = CauseGlossary.Read("""
            **Cause** (of a start):
            Why a start holds the item back. Upstream: *too few producers*, *unclear*. Downstream: *unclear*.

            - *too few producers*: the producers run at full speed and all they make arrives, but it isn't enough. **In plain words:** "more producers".

            **Start**:
            """);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => glossary.Quote(HeldBack.Starved));
        Assert.Contains("unclear", error.Message, StringComparison.Ordinal);
    }
}
