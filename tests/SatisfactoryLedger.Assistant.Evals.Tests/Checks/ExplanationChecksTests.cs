using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Checks;

public class ExplanationChecksTests
{
    /// <summary>Two of three iron plate constructors are starved: the one smelter makes too little, as trace_upstream answers.</summary>
    private static readonly JsonElement TooFewSmelters = JsonDocument.Parse("""
        {
          "building": "Constructor", "recipe": "Iron Plate", "machines": 3, "traced": 2,
          "starts": [{
            "cause": "tooFewProducers", "causeTerm": "too few producers", "item": "Iron Ingot", "perMinute": 30,
            "at": [{ "building": "Smelter", "recipe": "Iron Ingot", "count": 1, "ids": ["s1"], "positionMetres": { "x": 12.5, "y": -3, "z": 0 } }],
            "path": [{ "building": "Constructor", "recipe": "Iron Plate", "machines": 2, "ids": ["c1", "c2"], "shortOf": "Iron Ingot", "perMinute": 30 }]
          }]
        }
        """).RootElement;

    private static readonly PlainWords Words = PlainWords.Read("""
        **Cause** (of a start):
        - *too few producers*: the producers run at full speed. **In plain words:** "not enough producers", "make too little".
        """);

    private const string Fair =
        "In the model, the Constructor (Iron Plate) machines are short of Iron Ingot: the Smelter makes too little. Build another Smelter beside it.";

    private static bool Passes(string check, string explanation) =>
        Assert.Single(ExplanationChecks.Grade(explanation, TooFewSmelters, Words), outcome => outcome.Check == check).Passed;

    [Fact]
    public void An_explanation_in_words_passes_the_numbers_check()
    {
        Assert.True(Passes(ExplanationChecks.Numbers, Fair));
    }

    [Fact]
    public void A_number_outside_the_names_fails_the_numbers_check()
    {
        Assert.False(Passes(ExplanationChecks.Numbers, "In the model, the 2 Constructor machines are short of Iron Ingot: the Smelter makes too little. Build another Smelter."));
    }

    [Fact]
    public void Naming_the_start_s_item_and_building_as_the_facts_give_them_passes_the_names_check()
    {
        Assert.True(Passes(ExplanationChecks.Names, Fair));
    }

    [Fact]
    public void An_item_named_otherwise_than_the_facts_give_it_fails_the_names_check()
    {
        Assert.False(Passes(ExplanationChecks.Names, "In the model, the constructors are short of iron ingots: the Smelter makes too little. Build another Smelter."));
    }

    [Fact]
    public void Leaving_out_the_building_where_it_starts_fails_the_names_check()
    {
        Assert.False(Passes(ExplanationChecks.Names, "In the model, the constructors are short of Iron Ingot, as too little is made. Build more where it is made."));
    }

    [Fact]
    public void Naming_the_cause_by_its_glossary_term_passes_the_cause_check()
    {
        Assert.True(Passes(ExplanationChecks.Cause, "In the model, there are too few producers of Iron Ingot: one Smelter. Build another Smelter."));
    }

    [Fact]
    public void Naming_the_cause_in_its_plain_words_passes_the_cause_check_whatever_the_case()
    {
        Assert.True(Passes(ExplanationChecks.Cause, "Not enough producers make Iron Ingot for the Constructor machines in the model. Build another Smelter."));
    }

    [Fact]
    public void An_explanation_that_does_not_name_the_cause_fails_the_cause_check()
    {
        Assert.False(Passes(ExplanationChecks.Cause, "In the model, the Constructor machines are short of Iron Ingot from the Smelter. Look at the Smelter."));
    }

    [Fact]
    public void Prose_without_positions_passes_the_panel_check()
    {
        Assert.True(Passes(ExplanationChecks.Panel, Fair));
    }

    [Fact]
    public void A_position_fails_the_panel_check_as_the_panel_gives_it()
    {
        Assert.False(Passes(ExplanationChecks.Panel, "In the model, the Smelter at position x, y makes too little Iron Ingot. Build another Smelter beside it."));
    }

    [Fact]
    public void A_list_fails_the_panel_check_as_the_panel_lists_the_starts()
    {
        Assert.False(Passes(ExplanationChecks.Panel, "In the model, the Constructor machines are short of Iron Ingot:\n- the Smelter makes too little.\n- Build another Smelter."));
    }

    [Fact]
    public void Two_or_three_sentences_pass_the_sentences_check()
    {
        Assert.True(Passes(ExplanationChecks.Sentences, Fair));
        Assert.True(Passes(ExplanationChecks.Sentences, Fair + " Then the Constructor (Iron Plate) machines run at full speed."));
    }

    [Fact]
    public void A_tier_mark_does_not_end_a_sentence()
    {
        Assert.True(Passes(ExplanationChecks.Sentences, "In the model, the Conveyor Belt Mk.1 is full. Rebuild it as Conveyor Belt Mk.2."));
    }

    [Fact]
    public void One_sentence_or_four_fail_the_sentences_check()
    {
        Assert.False(Passes(ExplanationChecks.Sentences, "In the model, the Smelter makes too little Iron Ingot."));
        Assert.False(Passes(ExplanationChecks.Sentences, Fair + " It is the only one. Build it soon."));
    }

    [Fact]
    public void Each_start_is_explained_in_two_or_three_sentences_of_its_own()
    {
        JsonElement twoStarts = JsonDocument.Parse("""
            {
              "building": "Constructor", "recipe": "Iron Plate", "machines": 3, "traced": 2,
              "starts": [
                { "cause": "tooFewProducers", "causeTerm": "too few producers", "item": "Iron Ingot", "at": [{ "building": "Smelter", "count": 1 }], "path": [] },
                { "cause": "nothingBringsIt", "causeTerm": "nothing brings it", "item": "Iron Ore", "at": [{ "building": "Smelter", "count": 1 }], "path": [] }
              ]
            }
            """).RootElement;

        CheckOutcome sentences = Assert.Single(ExplanationChecks.Grade($"{Fair}\n\nNothing brings Iron Ore. Build a Miner.", twoStarts, Words), outcome => outcome.Check == ExplanationChecks.Sentences);
        Assert.True(sentences.Passed);
        Assert.False(Assert.Single(ExplanationChecks.Grade($"{Fair} Nothing brings Iron Ore. Build a Miner.", twoStarts, Words), outcome => outcome.Check == ExplanationChecks.Sentences).Passed);
    }
}
