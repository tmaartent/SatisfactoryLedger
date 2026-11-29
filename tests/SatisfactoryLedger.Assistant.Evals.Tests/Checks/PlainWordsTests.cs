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
    public void A_wording_with_a_gap_takes_any_words_in_it_within_one_sentence()
    {
        PlainWords words = PlainWords.Read("""
            **Cause** (of a start):
            - *too few producers*: the producers run at full speed. **In plain words:** "too few … producing".
            """);

        Assert.True(words.Says("There are too few Smelter machines producing Iron Ingot.", "too few producers"));
        Assert.False(words.Says("There are too few belts. The Smelter is producing Iron Ingot.", "too few producers"));
    }

    /// <summary>The owner's decision (2026-11-28), on the first answer Qwen gave in a trial of the runner.</summary>
    [Fact]
    public void Too_few_smelters_producing_it_says_too_few_producers()
    {
        Assert.True(PlainWords.FromGlossary().Says(
            "The Constructor (Iron Plate) machines are short of Iron Ingot because there are too few Smelter machines producing Iron Ingot.",
            "too few producers"));
    }

    /// <summary>The owner's decision (2026-11-29) on the judge's proposals 10 to 12 (step 137).</summary>
    [Theory]
    [InlineData("The Miner is producing all the Iron Ore it can.", "source at its limit")]
    [InlineData("The Iron Ingot can't be taken away from the Smelter machines.", "producer output blocked")]
    [InlineData("The Smelter machines' Iron Ingot is blocked from leaving.", "producer output blocked")]
    [InlineData("The Smelter machines are unable to get their Iron Ingot output away.", "producer output blocked")]
    [InlineData("The Drone Port lacks a drone that refuels with Battery.", "no drone refuels here")]
    public void A_fair_wording_the_judge_proposed_says_its_cause(string text, string term)
    {
        Assert.True(PlainWords.FromGlossary().Says(text, term));
    }

    /// <summary>The owner's decision (2026-11-29) on the answers of the next-step run (step 147): each from an answer.</summary>
    [Theory]
    [InlineData("There are not enough Smelter machines producing Iron Ingot.", "too few producers")]
    [InlineData("The Empty Canisters they produce are not getting away from the building.", "producer output blocked")]
    [InlineData("The Turbofuel produced by the Packager machines can't get away.", "producer output blocked")]
    [InlineData("The ledger finds no source brings it.", "nothing brings it")]
    [InlineData("There is no supply of Iron Ingot available.", "nothing brings it")]
    [InlineData("The Iron Ingot is not being brought to the Conveyor Belt Mk.1.", "nothing brings it")]
    [InlineData("Nothing is bringing it to the belt.", "nothing brings it")]
    [InlineData("There are too few Constructor machines running at full speed on all that's sent.", "too few consumers")]
    [InlineData("The Conveyor Belt Mk.1 at the output is leading to nothing.", "nowhere to go")]
    [InlineData("The Conveyor Belt Mk.1 at the output is connected to nowhere.", "nowhere to go")]
    [InlineData("A drone does not refuel at the Drone Port.", "no drone refuels here")]
    [InlineData("A drone doesn't refuel at the Drone Port.", "no drone refuels here")]
    public void A_fair_wording_beside_a_next_step_says_its_cause(string text, string term)
    {
        Assert.True(PlainWords.FromGlossary().Says(text, term));
    }

    /// <summary>
    /// Not supplied says nothing brings it, not that the supply isn't known; and the machines asked about lacking an
    /// input puts the lack on the wrong machines (step 147).
    /// </summary>
    [Theory]
    [InlineData("The Screws are not being supplied to the Storage Container.", "unknown supply")]
    [InlineData("The Storage Container is unable to supply Screws.", "unknown supply")]
    [InlineData("The Constructor (Iron Plate) machines are output blocked because they lack Screws.", "consumer starved")]
    public void A_wording_of_another_cause_does_not_say_this_one(string text, string term)
    {
        Assert.False(PlainWords.FromGlossary().Says(text, term));
    }

    /// <summary>A producer blocked on its input is another cause (the owner, 2026-11-29).</summary>
    [Fact]
    public void Producers_are_blocked_does_not_say_producer_output_blocked()
    {
        Assert.False(PlainWords.FromGlossary().Says("The Smelter producers are blocked.", "producer output blocked"));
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
