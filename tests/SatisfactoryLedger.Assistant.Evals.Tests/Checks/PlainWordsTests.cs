using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Checks;

/// <summary>The cause wordings are glossary content (ADR-0035): read from each cause term's In plain words line.</summary>
public class PlainWordsTests
{
    private const string Glossary = """
        **Bottleneck**:
        The first belt, lift or pipe of a line at its capacity. **In plain words:** "not a cause line".

        **Cause** (of a start):
        Why a start holds the item back. Upstream: *too few producers*, *bottleneck*. Downstream: *bottleneck*.

        Each term, with **In plain words:** how an explanation may also say it.
        - *too few producers*: the producers run at full speed. **In plain words:** "not enough producers", "make too little".
        - *bottleneck*: a belt at its capacity. **In plain words:** "at capacity".

        **Explanation**:
        A finding put in words.
        """;

    [Fact]
    public void A_cause_term_is_said_by_the_term_itself_or_by_its_plain_words()
    {
        PlainWords words = PlainWords.Read(Glossary);

        Assert.Equal(["too few producers", "not enough producers", "make too little"], words.For("too few producers"));
    }

    [Fact]
    public void Only_the_cause_entry_s_terms_are_read()
    {
        PlainWords words = PlainWords.Read(Glossary);

        Assert.Equal(["bottleneck", "at capacity"], words.For("bottleneck"));
        Assert.Equal(["too few producers", "bottleneck"], words.Terms);
    }

    [Fact]
    public void Every_cause_term_the_glossary_lists_has_its_plain_words()
    {
        PlainWords words = PlainWords.FromGlossary();

        Assert.All(words.Listed, term => Assert.Contains(term, words.Terms));
        Assert.Equal(15, words.Terms.Count);
        Assert.All(words.Terms, term => Assert.True(words.For(term).Count > 1, $"\"{term}\" has no In plain words."));
    }
}
