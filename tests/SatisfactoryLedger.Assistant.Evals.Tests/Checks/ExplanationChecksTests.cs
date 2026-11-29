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
        - *too few producers*: the producers run at full speed. **In plain words:** "not enough producers", "make too little", "makes too little".
        - *unknown supply*: a station or container. **In plain words:** "supply is unknown".
        """);

    /// <summary>An Assembler short of two inputs, as the "two starts" case's trace answers: each start with a cause of its own.</summary>
    private static readonly JsonElement TwoStarts = JsonDocument.Parse("""
        {
          "building": "Assembler", "recipe": "Reinforced Iron Plate", "machines": 1, "traced": 1,
          "starts": [
            { "cause": "tooFewProducers", "causeTerm": "too few producers", "item": "Iron Plate", "at": [{ "building": "Constructor", "count": 1 }], "path": [] },
            { "cause": "unknownSupply", "causeTerm": "unknown supply", "item": "Screws", "at": [{ "building": "Storage Container", "count": 1 }], "path": [] }
          ]
        }
        """).RootElement;

    private const string PlatesStart = "In the model, the Assembler is short of Iron Plate: the Constructor makes too little. Build another Constructor beside it.";

    private const string ScrewsStart = "In the model, the Assembler is short of Screws from a Storage Container. Its supply is unknown, so look at what fills it.";

    private static bool PassesTwoStarts(Check check, string explanation) =>
        Assert.Single(ExplanationChecks.Grade(explanation, TwoStarts, Words), outcome => outcome.Check == check).Passed;

    private const string Fair =
        "In the model, the Constructor (Iron Plate) machines are short of Iron Ingot: the Smelter makes too little. Build another Smelter beside it.";

    private static bool Passes(Check check, string explanation) =>
        Assert.Single(ExplanationChecks.Grade(explanation, TooFewSmelters, Words), outcome => outcome.Check == check).Passed;

    [Fact]
    public void An_explanation_in_words_passes_the_numbers_check()
    {
        Assert.True(Passes(Check.Numbers, Fair));
    }

    [Fact]
    public void A_number_outside_the_names_fails_the_numbers_check()
    {
        Assert.False(Passes(Check.Numbers, "In the model, the 2 Constructor machines are short of Iron Ingot: the Smelter makes too little. Build another Smelter."));
    }

    [Fact]
    public void Naming_the_start_s_item_and_building_as_the_facts_give_them_passes_the_names_check()
    {
        Assert.True(Passes(Check.Names, Fair));
    }

    [Fact]
    public void An_item_named_otherwise_than_the_facts_give_it_fails_the_names_check()
    {
        Assert.False(Passes(Check.Names, "In the model, the constructors are short of iron ingots: the Smelter makes too little. Build another Smelter."));
    }

    [Fact]
    public void Leaving_out_the_building_where_it_starts_fails_the_names_check()
    {
        Assert.False(Passes(Check.Names, "In the model, the constructors are short of Iron Ingot, as too little is made. Build more where it is made."));
    }

    [Fact]
    public void Naming_the_cause_by_its_glossary_term_passes_the_cause_check()
    {
        Assert.True(Passes(Check.Cause, "In the model, there are too few producers of Iron Ingot: one Smelter. Build another Smelter."));
    }

    [Fact]
    public void Naming_the_cause_in_its_plain_words_passes_the_cause_check_whatever_the_case()
    {
        Assert.True(Passes(Check.Cause, "Not enough producers make Iron Ingot for the Constructor machines in the model. Build another Smelter."));
    }

    /// <summary>The owner's decision (2026-11-28), on Qwen's answer in the runner's first trial: the glossary says it so.</summary>
    [Fact]
    public void Too_few_smelters_producing_it_passes_the_cause_check_of_too_few_producers()
    {
        const string qwen = "The Constructor (Iron Plate) machines are short of Iron Ingot because there are too few Smelter machines producing Iron Ingot. "
            + "The Smelter machines run at full speed and all of their output arrives at the Constructor machines, but there aren't enough of them to meet the demand.";

        Assert.True(Assert.Single(ExplanationChecks.Grade(qwen, TooFewSmelters, PlainWords.FromGlossary()), outcome => outcome.Check == Check.Cause).Passed);
    }

    [Fact]
    public void An_explanation_that_does_not_name_the_cause_fails_the_cause_check()
    {
        Assert.False(Passes(Check.Cause, "In the model, the Constructor machines are short of Iron Ingot from the Smelter. Look at the Smelter."));
    }

    [Fact]
    public void Prose_without_positions_passes_the_panel_check()
    {
        Assert.True(Passes(Check.Panel, Fair));
    }

    [Fact]
    public void A_position_fails_the_panel_check_as_the_panel_gives_it()
    {
        Assert.False(Passes(Check.Panel, "In the model, the Smelter at position x, y makes too little Iron Ingot. Build another Smelter beside it."));
    }

    [Fact]
    public void A_list_fails_the_panel_check_as_the_panel_lists_the_starts()
    {
        Assert.False(Passes(Check.Panel, "In the model, the Constructor machines are short of Iron Ingot:\n- the Smelter makes too little.\n- Build another Smelter."));
    }

    [Fact]
    public void Two_or_three_sentences_pass_the_sentences_check()
    {
        Assert.True(Passes(Check.Sentences, Fair));
        Assert.True(Passes(Check.Sentences, Fair + " Then the Constructor (Iron Plate) machines run at full speed."));
    }

    [Fact]
    public void A_tier_mark_does_not_end_a_sentence()
    {
        Assert.True(Passes(Check.Sentences, "In the model, the Conveyor Belt Mk.1 is full. Rebuild it as Conveyor Belt Mk.2."));
    }

    [Fact]
    public void One_sentence_or_four_fail_the_sentences_check()
    {
        Assert.False(Passes(Check.Sentences, "In the model, the Smelter makes too little Iron Ingot."));
        Assert.False(Passes(Check.Sentences, Fair + " It is the only one. Build it soon."));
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

        CheckOutcome sentences = Assert.Single(ExplanationChecks.Grade($"{Fair}\n\nNothing brings Iron Ore. Build a Miner.", twoStarts, Words), outcome => outcome.Check == Check.Sentences);
        Assert.True(sentences.Passed);
        Assert.False(Assert.Single(ExplanationChecks.Grade($"{Fair} Nothing brings Iron Ore. Build a Miner.", twoStarts, Words), outcome => outcome.Check == Check.Sentences).Passed);
    }

    [Fact]
    public void A_paragraph_per_start_each_naming_its_own_start_passes_the_names_and_cause_checks()
    {
        string answer = $"{PlatesStart}\n\n{ScrewsStart}";

        Assert.True(PassesTwoStarts(Check.Names, answer));
        Assert.True(PassesTwoStarts(Check.Cause, answer));
    }

    /// <summary>Step 65: one start picked out of several and told twice, the other start's names only in passing.</summary>
    [Fact]
    public void A_start_s_names_in_another_start_s_paragraph_fail_the_names_check()
    {
        const string inPassing = "In the model, the Assembler is short of Iron Plate, not of Screws from the Storage Container. The Constructor makes too little.";

        Assert.False(PassesTwoStarts(Check.Names, $"{inPassing}\n\n{PlatesStart}"));
    }

    /// <summary>Step 65: causes merged into one paragraph, and the other start's paragraph left without its own.</summary>
    [Fact]
    public void A_start_s_cause_named_in_another_start_s_paragraph_fails_the_cause_check()
    {
        const string merged = "In the model, the Assembler is short of Iron Plate: the Constructor makes too little, and the supply is unknown. Look at both.";
        const string withoutCause = "In the model, the Assembler is short of Screws from a Storage Container. Look at the Storage Container.";

        Assert.False(PassesTwoStarts(Check.Cause, $"{merged}\n\n{withoutCause}"));
    }
}
