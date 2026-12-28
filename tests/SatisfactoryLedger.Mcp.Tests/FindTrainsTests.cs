using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class FindTrainsTests
{
    [Fact]
    public async Task Finds_a_train_by_part_of_its_name_in_any_case_with_its_cars_and_length()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "iron EX" });

        Assert.Equal(1, found.GetProperty("total").GetInt32());
        Assert.False(found.TryGetProperty("leftOut", out _));
        JsonElement train = Assert.Single(found.GetProperty("matches").EnumerateArray());
        Assert.Equal("Iron Express", train.GetProperty("name").GetString());
        Assert.Equal(2, train.GetProperty("locomotives").GetInt32());
        Assert.Equal(2, train.GetProperty("freightWagons").GetInt32());
        Assert.Equal(120.5, train.GetProperty("lengthMetres").GetDouble());
        Assert.True(train.GetProperty("twoHeaded").GetBoolean());
    }

    [Fact]
    public async Task Gives_a_trains_route_as_its_stops_in_order_with_each_legs_length_and_no_ids()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "Iron Express" });

        JsonElement train = found.GetProperty("matches")[0];
        Assert.Equal(["Coal Mine", "Steel Works"], train.GetProperty("stops").EnumerateArray().Select(stop => stop.GetString()));
        Assert.Equal(
            [("Coal Mine", "Steel Works", 812.5), ("Steel Works", "Coal Mine", 790)],
            train.GetProperty("legs").EnumerateArray().Select(leg =>
                (leg.GetProperty("from").GetString(), leg.GetProperty("to").GetString(), leg.GetProperty("lengthMetres").GetDouble())));
        Assert.False(train.TryGetProperty("cannotDrive", out _));
        Assert.DoesNotContain("track-7", found.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("\"s-1\"", found.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_why_a_train_cannot_drive_a_leg()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "hauler" });

        JsonElement train = found.GetProperty("matches")[0];
        Assert.Equal(["Coal Mine", "Steel Works", "a train station that is gone"], train.GetProperty("stops").EnumerateArray().Select(stop => stop.GetString()));
        Assert.Equal(
            [
                ("Coal Mine", "Steel Works", "two routes of equal length, so not predicted"),
                ("Steel Works", "a train station that is gone", "the train station is gone"),
                ("Steel Works", "Coal Mine", "no path"),
            ],
            train.GetProperty("cannotDrive").EnumerateArray().Select(leg =>
                (leg.GetProperty("from").GetString(), leg.GetProperty("to").GetString(), leg.GetProperty("why").GetString())));
    }

    [Fact]
    public async Task Gives_a_leg_that_signals_keep_the_train_from_as_one_it_cannot_drive()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainsThatSignalsOrTheirLocomotivesStop());

        JsonElement train = (await server.CallAsync("find_trains", new() { ["name"] = "Kept Off" })).GetProperty("matches")[0];

        Assert.Equal("Coal Mine", Assert.Single(train.GetProperty("legs").EnumerateArray()).GetProperty("from").GetString());
        JsonElement kept = Assert.Single(train.GetProperty("cannotDrive").EnumerateArray());
        Assert.Equal(("Steel Works", "Coal Mine"), (kept.GetProperty("from").GetString(), kept.GetProperty("to").GetString()));
        Assert.Equal("station unreachable with signals: there is a way, but the signals don't let the train take it", kept.GetProperty("why").GetString());
    }

    [Fact]
    public async Task Says_that_a_trains_locomotives_keep_it_from_its_legs()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainsThatSignalsOrTheirLocomotivesStop());

        JsonElement train = (await server.CallAsync("find_trains", new() { ["name"] = "Pushed" })).GetProperty("matches")[0];

        Assert.Equal(
            "invalid locomotive placement: the train can't drive itself",
            Assert.Single(train.GetProperty("cannotDrive").EnumerateArray()).GetProperty("why").GetString());
    }

    [Fact]
    public async Task Gives_the_trains_without_a_name_when_asked_with_an_empty_one()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainsAndStationsWithoutAName());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "" });

        Assert.Equal(
            ["a train without a name", "a train without a name"],
            found.GetProperty("matches").EnumerateArray().Select(train => train.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task Says_which_kinds_of_train_risk_were_not_checked_beside_the_trains()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "Iron Express" });

        JsonElement kind = Assert.Single(found.GetProperty("risksNotChecked").GetProperty("kinds").EnumerateArray());
        Assert.Equal(
            ("doesNotFitAfterPathSignal", "No room after a path signal", "The snapshot doesn't say how long the cars are."),
            (kind.GetProperty("kind").GetString(), kind.GetProperty("title").GetString(), kind.GetProperty("because").GetString()));
    }

    [Fact]
    public async Task Gives_a_trains_risks_in_the_one_shape_the_worst_first_also_where_it_is_held_up()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "Coal Runner" });

        JsonElement risks = found.GetProperty("matches")[0].GetProperty("risks");
        Assert.Equal(
            ["Coal Runner and Ore Hauler", "Iron Express, between Coal Mine and Steel Works, holding up Coal Runner"],
            risks.EnumerateArray().Select(risk => risk.GetProperty("where").GetString()));
        Assert.Equal("train", risks[0].GetProperty("family").GetString());
        Assert.Equal("canLock", risks[0].GetProperty("order").GetString());
    }

    [Fact]
    public async Task Gives_every_train_that_matches_up_to_the_limit_and_says_how_many_it_left_out()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "r", ["limit"] = 2 });

        Assert.Equal(3, found.GetProperty("total").GetInt32());
        Assert.Equal(["Coal Runner", "Iron Express"], found.GetProperty("matches").EnumerateArray().Select(train => train.GetProperty("name").GetString()));
        Assert.Equal("1 more matches: ask for a higher limit, or for more of the name.", found.GetProperty("leftOut").GetString());
    }

    [Fact]
    public async Task Gives_the_train_with_exactly_that_name_before_those_with_it_in_theirs()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithManyTrainsTooLong(25));

        JsonElement found = await server.CallAsync("find_trains", new() { ["name"] = "train 2", ["limit"] = 1 });

        Assert.Equal("Train 2", found.GetProperty("matches")[0].GetProperty("name").GetString());
        Assert.Equal(7, found.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Names_the_closest_trains_first_when_none_is_called_that()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("find_trains", new() { ["name"] = "Ore Hualer" });

        Assert.Contains("No train is called \"Ore Hualer\". The closest names: Ore Hauler, ", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Finds_a_misspelt_word_of_a_longer_name_among_the_closest()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("find_trains", new() { ["name"] = "expres5" });

        Assert.Contains("The closest names: Iron Express, ", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_why_there_are_no_trains_in_a_snapshot_whose_trains_were_not_read()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainsNotRead());

        string error = await server.CallFailingAsync("find_trains", new() { ["name"] = "Iron" });

        Assert.Contains("There's no train to look among. The snapshot doesn't hold its trains", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_the_trains_are_still_being_worked_out()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksPending());

        string error = await server.CallFailingAsync("find_trains", new() { ["name"] = "Iron" });

        Assert.Contains("The trains of this snapshot are still being worked out. Ask again", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_the_reason_the_trains_could_not_be_worked_out()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksFailed());

        string error = await server.CallFailingAsync("find_trains", new() { ["name"] = "Iron" });

        Assert.Contains("A track joins itself.", error, StringComparison.Ordinal);
    }
}
