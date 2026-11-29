using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.Extensions.AI;

using SatisfactoryLedger.Mcp.Answers;

namespace SatisfactoryLedger.Assistant.Tests;

public class ExplanationTests
{
    /// <summary>Two of three iron plate constructors are starved: the one smelter makes too little, as trace_upstream answers.</summary>
    private const string ShortageTrace = """
        {
          "building": "Constructor", "recipe": "Iron Plate", "machines": 3, "traced": 2,
          "starts": [{
            "cause": "tooFewProducers", "causeTerm": "too few producers", "item": "Iron Ingot", "perMinute": 30,
            "at": [{ "building": "Smelter", "recipe": "Iron Ingot", "count": 1, "ids": ["Build_SmelterMk1_C_1"], "positionMetres": { "x": 12.5, "y": -3, "z": 0 } }],
            "path": [{ "building": "Constructor", "recipe": "Iron Plate", "machines": 2, "ids": ["Build_ConstructorMk1_C_1", "Build_ConstructorMk1_C_2"], "shortOf": "Iron Ingot", "perMinute": 30 }]
          }]
        }
        """;

    private const string BlockageTrace = """
        {
          "building": "Smelter", "recipe": "Iron Ingot", "machines": 1, "traced": 1,
          "starts": [{ "cause": "tooFewConsumers", "causeTerm": "too few consumers", "item": "Iron Ingot", "perMinute": 15, "at": [], "path": [] }]
        }
        """;

    private const string NothingHeldBack = """
        { "building": "Smelter", "recipe": "Iron Ingot", "machines": 1, "traced": 0, "starts": [], "note": "None of the 1 Smelter (Iron Ingot) machines is starved: there's nothing to trace." }
        """;

    private const string Explanation =
        "In the model, the Constructors are short of Iron Ingot: too few smelters make it. Build another Smelter next to the one there.";

    private static readonly object StarvedConstructors = new
    {
        snapshotId = "s1", building = "Build_ConstructorMk1_C", recipe = "Recipe_IronPlate_C", limit = "starved",
    };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static async Task<JsonElement> ExplainAsync(AssistantTestServer server, object request)
    {
        HttpResponseMessage response = await server.Client.PostAsJsonAsync("/api/v1/assistant/explanations", request, Cancellation);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Cancellation));
        return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
    }

    [Fact]
    public async Task Explains_a_starved_finding_from_where_its_shortage_starts()
    {
        FakeLedger ledger = new FakeLedger().Answer("trace_upstream", ShortageTrace);
        await using var server = await AssistantTestServer.StartAsync(ledger, new FakeChatClient(Explanation));

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        Assert.Equal(Explanation, explanation.GetProperty("text").GetString());
        Assert.Equal(FakeChatClient.Model, explanation.GetProperty("model").GetString());
        Assert.Equal(("trace_upstream", "Build_ConstructorMk1_C", "Recipe_IronPlate_C", "s1"), Assert.Single(ledger.Asked));
        JsonElement facts = explanation.GetProperty("facts");
        Assert.Equal("trace_upstream", facts.GetProperty("tool").GetString());
        Assert.Equal("tooFewProducers", facts.GetProperty("answer").GetProperty("starts")[0].GetProperty("cause").GetString());
        Assert.Empty(explanation.GetProperty("unsupportedNumbers").EnumerateArray());
    }

    [Fact]
    public async Task Grounds_the_model_in_the_trace_and_in_the_tool_s_own_description()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", ShortageTrace), chat);

        await ExplainAsync(server, StarvedConstructors);

        ChatMessage system = Assert.Single(chat.Messages, message => message.Role == ChatRole.System);
        Assert.Contains(FakeLedgerTools.UpstreamDescription, system.Text, StringComparison.Ordinal);
        ChatMessage question = Assert.Single(chat.Messages, message => message.Role == ChatRole.User);
        Assert.Contains("Constructor (Iron Plate)", question.Text, StringComparison.Ordinal);
        Assert.Contains("starved", question.Text, StringComparison.Ordinal);
        Assert.Contains("\"Smelter\"", question.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_the_model_each_cause_by_the_ledger_s_term_alone_so_it_does_not_repeat_the_code()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", ShortageTrace), chat);

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        ChatMessage question = Assert.Single(chat.Messages, message => message.Role == ChatRole.User);
        Assert.Contains("\"cause\":\"too few producers\"", question.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("tooFewProducers", question.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("causeTerm", question.Text, StringComparison.Ordinal);
        Assert.Equal("tooFewProducers", explanation.GetProperty("facts").GetProperty("answer").GetProperty("starts")[0].GetProperty("cause").GetString());
    }

    [Fact]
    public async Task Leaves_the_machines_ids_and_positions_out_of_what_the_model_reads_but_not_out_of_the_facts_shown()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", ShortageTrace), chat);

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        ChatMessage question = Assert.Single(chat.Messages, message => message.Role == ChatRole.User);
        Assert.DoesNotContain("Build_SmelterMk1_C_1", question.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("positionMetres", question.Text, StringComparison.Ordinal);
        Assert.Contains("\"Smelter\"", question.Text, StringComparison.Ordinal);
        JsonElement at = explanation.GetProperty("facts").GetProperty("answer").GetProperty("starts")[0].GetProperty("at")[0];
        Assert.Equal("Build_SmelterMk1_C_1", at.GetProperty("ids")[0].GetString());
        Assert.Equal(12.5, at.GetProperty("positionMetres").GetProperty("x").GetDouble());
    }

    [Fact]
    public async Task Gives_the_model_what_a_bottleneck_needs_as_the_next_step_so_it_suggests_no_tier_the_game_lacks()
    {
        const string fullMk6 = """
            {
              "building": "Assembler", "recipe": "Alternate: Quickwire Stator", "machines": 15, "traced": 6,
              "starts": [{
                "cause": "beltFull", "causeTerm": "bottleneck", "item": "Quickwire", "perMinute": 1200,
                "at": [{ "building": "Conveyor Belt Mk.6", "count": 1, "ids": ["belt-1"] }],
                "path": [], "moreCapacity": { "tier": "Conveyor Belt Mk.6", "lines": 2, "carriesPerMinute": 1550 }
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", fullMk6), chat);

        await ExplainAsync(server, StarvedConstructors);

        Assert.Contains("nextStep", Assert.Single(chat.Messages, message => message.Role == ChatRole.System).Text, StringComparison.Ordinal);
        string question = Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text;
        Assert.Contains("\"nextStep\":\"Lay another Conveyor Belt Mk.6 beside it.\"", question, StringComparison.Ordinal);
        Assert.DoesNotContain("moreCapacity", question, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Conveyor Belt Mk.4", 1, "Rebuild it as Conveyor Belt Mk.4.")]
    [InlineData("Conveyor Belt Mk.6", 2, "Rebuild it as lines of Conveyor Belt Mk.6 side by side.")]
    public async Task Words_the_next_step_for_a_bottleneck_below_the_tier_it_needs_as_a_rebuild(string tier, int lines, string nextStep)
    {
        string fullMk3 = $$"""
            {
              "building": "Constructor", "recipe": "Iron Plate", "machines": 3, "traced": 2,
              "starts": [{
                "cause": "beltFull", "causeTerm": "bottleneck", "item": "Iron Ingot", "perMinute": 270,
                "at": [{ "building": "Conveyor Belt Mk.3", "count": 1, "ids": ["belt-1"] }],
                "path": [], "moreCapacity": { "tier": "{{tier}}", "lines": {{lines}}, "carriesPerMinute": 450 }
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", fullMk3), chat);

        await ExplainAsync(server, StarvedConstructors);

        Assert.Contains($"\"nextStep\":\"{nextStep}\"", Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lays_more_lines_beside_a_bottleneck_of_the_tier_it_needs_already_without_saying_how_many()
    {
        const string fullMk6 = """
            {
              "building": "Assembler", "recipe": "Alternate: Steel Rotor", "machines": 21, "traced": 9,
              "starts": [{
                "cause": "beltFull", "causeTerm": "bottleneck", "item": "Wire", "perMinute": 1200,
                "at": [{ "building": "Conveyor Belt Mk.6", "count": 1, "ids": ["belt-1"] }],
                "path": [], "moreCapacity": { "tier": "Conveyor Belt Mk.6", "lines": 3, "carriesPerMinute": 2400 }
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", fullMk6), chat);

        await ExplainAsync(server, StarvedConstructors);

        Assert.Contains(
            "\"nextStep\":\"Lay more lines of Conveyor Belt Mk.6 beside it.\"",
            Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_the_model_no_numbers_so_it_cannot_pin_one_on_the_wrong_thing()
    {
        const string fullMk6 = """
            {
              "building": "Assembler", "recipe": "Alternate: Steel Rotor", "machines": 21, "traced": 9,
              "starts": [{
                "cause": "beltFull", "causeTerm": "bottleneck", "item": "Wire", "perMinute": 1200,
                "at": [{ "building": "Conveyor Belt Mk.6", "count": 1, "ids": ["belt-1"] }],
                "path": [{ "building": "Assembler", "recipe": "Alternate: Steel Rotor", "machines": 9, "ids": ["a1"], "shortOf": "Wire", "perMinute": 1462.03 }],
                "moreCapacity": { "tier": "Conveyor Belt Mk.6", "lines": 2, "carriesPerMinute": 1462.03 }
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", fullMk6), chat);

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        string question = Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text;
        // Only the 6 of Mk.6, a name.
        Assert.All(Regex.Matches(question, @"\d+(?:\.\d+)?"), number => Assert.Equal("6", number.Value));
        Assert.Equal(21, explanation.GetProperty("facts").GetProperty("answer").GetProperty("machines").GetInt32());
    }

    /// <summary>
    /// Three iron wire constructors are short of Iron Ingot for two reasons: two smelters get no Iron Ore, and the ingots
    /// of the others are taken by other constructors first.
    /// </summary>
    private const string TwoStarts = """
        {
          "building": "Constructor", "recipe": "Alternate: Iron Wire", "machines": 14, "traced": 3,
          "starts": [
            {
              "cause": "nothingBringsIt", "causeTerm": "nothing brings it", "item": "Iron Ore", "perMinute": 0,
              "at": [{ "building": "Smelter", "recipe": "Iron Ingot", "count": 2, "ids": ["s1"] }],
              "path": [
                { "building": "Constructor", "recipe": "Alternate: Iron Wire", "machines": 3, "ids": ["c1"], "shortOf": "Iron Ingot", "perMinute": 58.59 },
                { "building": "Smelter", "recipe": "Iron Ingot", "machines": 2, "ids": ["s1"], "shortOf": "Iron Ore", "perMinute": 60 }
              ]
            },
            {
              "cause": "takenByOthers", "causeTerm": "taken by others", "item": "Iron Ingot", "perMinute": 2340,
              "at": [{ "building": "Smelter", "recipe": "Iron Ingot", "count": 78, "ids": ["s2"] }],
              "path": [{ "building": "Constructor", "recipe": "Alternate: Iron Wire", "machines": 3, "ids": ["c1"], "shortOf": "Iron Ingot", "perMinute": 58.59 }],
              "others": [{ "building": "AWESOME Sink", "count": 2, "ids": ["sink-1"], "perMinute": 482.56 }]
            }
          ]
        }
        """;

    [Fact]
    public async Task Asks_the_model_about_each_start_on_its_own_so_two_causes_are_not_merged()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", TwoStarts), chat);

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        Assert.Collection(
            chat.Questions,
            first =>
            {
                Assert.Contains("\"cause\":\"nothing brings it\"", first, StringComparison.Ordinal);
                Assert.DoesNotContain("taken by others", first, StringComparison.Ordinal);
            },
            second =>
            {
                Assert.Contains("\"cause\":\"taken by others\"", second, StringComparison.Ordinal);
                Assert.DoesNotContain("nothing brings it", second, StringComparison.Ordinal);
            });
        Assert.Equal($"{Explanation}\n\n{Explanation}", explanation.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Tells_the_model_the_other_starts_are_explained_beside_it()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", TwoStarts), chat);

        await ExplainAsync(server, StarvedConstructors);

        Assert.Contains("one of several places", chat.Questions[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_out_who_else_takes_it_as_the_panel_names_them()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", TwoStarts), chat);

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        Assert.All(chat.Questions, question => Assert.DoesNotContain("AWESOME Sink", question, StringComparison.Ordinal));
        Assert.Equal("AWESOME Sink", explanation.GetProperty("facts").GetProperty("answer").GetProperty("starts")[1].GetProperty("others")[0].GetProperty("building").GetString());
    }

    [Fact]
    public async Task Words_the_way_to_a_start_further_up_so_the_model_names_what_the_machines_asked_about_lack()
    {
        const string sulfur = """
            {
              "building": "Assembler", "recipe": "Nobelisk", "machines": 6, "traced": 6,
              "starts": [{
                "cause": "takenByOthers", "causeTerm": "taken by others", "item": "Sulfur", "perMinute": 600,
                "at": [{ "building": "Miner Mk.3", "count": 1, "ids": ["miner-1"] }],
                "path": [
                  { "building": "Assembler", "recipe": "Nobelisk", "machines": 6, "ids": ["n1"], "shortOf": "Black Powder", "perMinute": 30 },
                  { "building": "Assembler", "recipe": "Black Powder", "machines": 6, "ids": ["b1"], "shortOf": "Sulfur", "perMinute": 60 }
                ]
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", sulfur), chat);

        await ExplainAsync(server, StarvedConstructors);

        string question = Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text;
        Assert.Contains(
            "\"way\":\"The Assembler (Nobelisk) machines are short of Black Powder, made by the Assembler (Black Powder) machines, which are short of Sulfur.\"",
            question,
            StringComparison.Ordinal);
        Assert.DoesNotContain("\"path\"", question, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Words_the_way_downstream_by_what_the_machines_cannot_get_away()
    {
        const string plates = """
            {
              "building": "Smelter", "recipe": "Iron Ingot", "machines": 1, "traced": 1,
              "starts": [{
                "cause": "tooFewConsumers", "causeTerm": "too few consumers", "item": "Iron Plate", "perMinute": 20, "at": [],
                "path": [
                  { "building": "Smelter", "recipe": "Iron Ingot", "machines": 1, "ids": ["s1"], "cannotLeave": "Iron Ingot", "perMinute": 15 },
                  { "building": "Constructor", "recipe": "Iron Plate", "machines": 2, "ids": ["c1"], "cannotLeave": "Iron Plate", "perMinute": 10 },
                  { "building": "Constructor", "recipe": "Alternate: Coated Iron Plate", "machines": 1, "ids": ["c2"], "cannotLeave": "Iron Plate", "perMinute": 5 }
                ]
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_downstream", plates), chat);

        await ExplainAsync(server, new { snapshotId = "s1", building = "Build_SmelterMk1_C", limit = "outputBlocked" });

        Assert.Contains(
            "\"way\":\"The Smelter (Iron Ingot) machines can't get Iron Ingot away, to the Constructor (Iron Plate) and Constructor (Alternate: Coated Iron Plate) machines, which can't get Iron Plate away.\"",
            Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_inputs_a_starved_consumer_lacks_without_their_numbers()
    {
        const string screws = """
            {
              "building": "Constructor", "recipe": "Iron Rod", "machines": 1, "traced": 1,
              "starts": [{
                "cause": "consumerStarved", "causeTerm": "consumer starved", "item": "Iron Rod", "perMinute": 10,
                "at": [{ "building": "Assembler", "recipe": "Reinforced Iron Plate", "count": 1, "ids": ["a1"] }],
                "path": [{ "building": "Constructor", "recipe": "Iron Rod", "machines": 1, "ids": ["c1"], "cannotLeave": "Iron Rod", "perMinute": 10 }],
                "shortOf": { "Screws": 0, "Iron Plate": 40 }
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_downstream", screws), chat);

        await ExplainAsync(server, new { snapshotId = "s1", building = "Build_ConstructorMk1_C", limit = "outputBlocked" });

        Assert.Contains(
            "\"shortOf\":[\"Screws\",\"Iron Plate\"]",
            Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_a_start_without_a_recipe_has_no_recipe_set_where_it_is()
    {
        const string noRecipe = """
            {
              "building": "Constructor", "recipe": "Iron Plate", "machines": 1, "traced": 1,
              "starts": [{
                "cause": "noRecipe", "causeTerm": "without a recipe", "item": "Iron Ingot", "perMinute": 0,
                "at": [{ "building": "Smelter", "count": 1, "ids": ["smelter"] }],
                "path": [{ "building": "Constructor", "recipe": "Iron Plate", "machines": 1, "ids": ["plates"], "shortOf": "Iron Ingot", "perMinute": 30 }]
              }]
            }
            """;
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", noRecipe), chat);

        await ExplainAsync(server, new { snapshotId = "s1", building = "Build_ConstructorMk1_C", recipe = "Recipe_IronPlate_C", limit = "starved" });

        Assert.Contains(
            "\"at\":[{\"building\":\"Smelter\",\"recipe\":\"none set\"}]",
            Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("tooFewProducers", "Iron Ingot", "Smelter", "Build more Smelter machines that make Iron Ingot.")]
    [InlineData("sourceAtLimit", "Iron Ore", "Miner Mk.1", "Upgrade the Miner Mk.1, or build another one for Iron Ore.")]
    [InlineData("takenByOthers", "Iron Ingot", "Smelter", "Build another Smelter that makes Iron Ingot, for the machines asked about alone.")]
    [InlineData("nothingBringsIt", "Iron Ingot", "Conveyor Belt Mk.1", "Connect a producer of Iron Ingot to the Conveyor Belt Mk.1.")]
    [InlineData("noRecipe", "Iron Ingot", "Smelter", "Set the Smelter's recipe to one that makes Iron Ingot.")]
    [InlineData("unknownSupply", "Iron Ingot", "Storage Container", "Check that enough Iron Ingot reaches the Storage Container.")]
    [InlineData("producerOutputBlocked", "Empty Canister", "Packager", "Give every output of the Packager machines a way out, so they keep making Empty Canister.")]
    [InlineData("unclear", "Iron Ore", "Miner Mk.1", "Look at the Miner Mk.1 in the game to see what holds back the Iron Ore.")]
    [InlineData("tooFewConsumers", "Iron Ingot", "Constructor", "Build more Constructor machines that take Iron Ingot.")]
    [InlineData("suppliedByOthers", "Iron Ingot", "Constructor", "Send the Constructor machines less Iron Ingot from other producers.")]
    [InlineData("consumerStarved", "Iron Plate", "Assembler", "Bring the Assembler machines more of their other inputs, so they take more Iron Plate.")]
    [InlineData("storageFull", "Iron Ingot", "Storage Container", "Empty the Storage Container, or build a line that takes the Iron Ingot on from it.")]
    [InlineData("nowhereToGo", "Iron Ingot", "Conveyor Belt Mk.1", "Connect the Conveyor Belt Mk.1 to a machine that takes Iron Ingot.")]
    [InlineData("noDroneRefuels", "Packaged Fuel", "Drone Port", "Send a drone to refuel at the Drone Port, or take the Packaged Fuel out of its fuel slot.")]
    public async Task Gives_the_model_a_next_step_written_from_the_start_s_cause_its_item_and_its_building(
        string cause, string item, string building, string nextStep)
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", OneStart(cause, item, building)), chat);

        await ExplainAsync(server, StarvedConstructors);

        Assert.Contains($"\"nextStep\":\"{nextStep}\"", Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text, StringComparison.Ordinal);
    }

    /// <summary>Every cause the MCP server has a term for: one added without a next step fails here.</summary>
    public static TheoryData<string> Causes => [.. TraceCauses.Codes];

    [Theory]
    [MemberData(nameof(Causes))]
    public async Task Gives_the_model_a_next_step_for_a_start_of_every_cause(string cause)
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", OneStart(cause, "Iron Ingot", "Smelter")), chat);

        await ExplainAsync(server, StarvedConstructors);

        Assert.Contains("\"nextStep\":\"", Assert.Single(chat.Messages, message => message.Role == ChatRole.User).Text, StringComparison.Ordinal);
    }

    /// <summary>A trace with one start of the cause, at one group of the building; a bottleneck with what it needs.</summary>
    private static string OneStart(string cause, string item, string building)
    {
        string more = cause == "beltFull" ? """, "moreCapacity": { "tier": "Conveyor Belt Mk.2", "lines": 1, "carriesPerMinute": 120 }""" : "";
        return $$"""
            {
              "building": "Constructor", "recipe": "Iron Plate", "machines": 1, "traced": 1,
              "starts": [{
                "cause": "{{cause}}", "causeTerm": "{{TraceCauses.TermOf(cause)}}", "item": "{{item}}", "perMinute": 30,
                "at": [{ "building": "{{building}}", "count": 1, "ids": ["start"] }],
                "path": []{{more}}
              }]
            }
            """;
    }

    [Fact]
    public async Task Traces_an_output_blocked_finding_downstream()
    {
        var chat = new FakeChatClient("The Smelter makes more Iron Ingot than its consumers take.");
        FakeLedger ledger = new FakeLedger().Answer("trace_downstream", BlockageTrace);
        await using var server = await AssistantTestServer.StartAsync(ledger, chat);

        JsonElement explanation = await ExplainAsync(server, new { snapshotId = "s1", building = "Build_SmelterMk1_C", limit = "outputBlocked" });

        Assert.Equal(("trace_downstream", "Build_SmelterMk1_C", null, "s1"), Assert.Single(ledger.Asked));
        Assert.Contains(FakeLedgerTools.DownstreamDescription, chat.Messages[0].Text, StringComparison.Ordinal);
        Assert.Contains("output blocked", chat.Messages[1].Text, StringComparison.Ordinal);
        Assert.Equal("trace_downstream", explanation.GetProperty("facts").GetProperty("tool").GetString());
    }

    [Fact]
    public async Task Flags_the_numbers_the_model_wrote_even_those_from_the_facts()
    {
        var chat = new FakeChatClient("They need 45 a minute and get 30, so they are short by 15.");
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", ShortageTrace), chat);

        JsonElement explanation = await ExplainAsync(server, StarvedConstructors);

        Assert.Equal(["45", "30", "15"], explanation.GetProperty("unsupportedNumbers").EnumerateArray().Select(number => number.GetString()));
    }

    [Fact]
    public async Task Gives_the_trace_s_note_without_asking_a_model_when_none_of_the_machines_is_held_back()
    {
        var chat = new FakeChatClient(Explanation);
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", NothingHeldBack), chat);

        JsonElement explanation = await ExplainAsync(server, new { snapshotId = "s1", building = "Build_SmelterMk1_C", limit = "starved" });

        Assert.Equal(0, chat.Calls);
        Assert.StartsWith("None of the 1 Smelter", explanation.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Null, explanation.GetProperty("model").ValueKind);
    }

    [Fact]
    public async Task Asks_no_model_when_the_trace_finds_no_start_for_the_held_back_machines()
    {
        const string noStart = """{ "building": "Blender", "recipe": "Alternate: Nitro Rocket Fuel", "machines": 12, "traced": 2, "starts": [] }""";
        var chat = new FakeChatClient("They are output blocked because there are too few consumers downstream.");
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_downstream", noStart), chat);

        JsonElement explanation = await ExplainAsync(server, new { snapshotId = "s1", building = "Build_Blender_C", limit = "outputBlocked" });

        Assert.Equal(0, chat.Calls);
        Assert.Equal(JsonValueKind.Null, explanation.GetProperty("model").ValueKind);
        Assert.Contains("found no start", explanation.GetProperty("text").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Passes_on_what_the_ledger_could_not_answer()
    {
        FakeLedger ledger = new FakeLedger().Fail("trace_upstream", "This snapshot is still being analysed. Ask again in a little while.");
        await using var server = await AssistantTestServer.StartAsync(ledger, new FakeChatClient(Explanation));

        HttpResponseMessage response = await server.Client.PostAsJsonAsync("/api/v1/assistant/explanations", StarvedConstructors, Cancellation);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("still being analysed", await response.Content.ReadAsStringAsync(Cancellation), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refuses_a_model_it_does_not_have_naming_the_ones_it_has()
    {
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger().Answer("trace_upstream", ShortageTrace), new FakeChatClient(Explanation));

        HttpResponseMessage response = await server.Client.PostAsJsonAsync(
            "/api/v1/assistant/explanations",
            new { snapshotId = "s1", building = "Build_ConstructorMk1_C", limit = "starved", model = "claude" },
            Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("local", await response.Content.ReadAsStringAsync(Cancellation), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lists_its_models_with_the_model_each_runs()
    {
        await using var server = await AssistantTestServer.StartAsync(new FakeLedger(), new FakeChatClient(Explanation));

        JsonElement models = await server.Client.GetFromJsonAsync<JsonElement>("/api/v1/assistant/models", Cancellation);

        JsonElement model = Assert.Single(models.EnumerateArray());
        Assert.Equal(("local", FakeChatClient.Model), (model.GetProperty("key").GetString(), model.GetProperty("model").GetString()));
    }
}
