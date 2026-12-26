using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class DesignRiskToolsTests
{
    [Fact]
    public async Task Lists_a_train_risk_in_the_one_shape_saying_where_it_sits_in_names()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "train", ["kind"] = "longerThanItsPlatforms" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("train", risk.GetProperty("family").GetString());
        Assert.Equal("longerThanItsPlatforms", risk.GetProperty("kind").GetString());
        Assert.Equal("Longer than its platforms", risk.GetProperty("title").GetString());
        Assert.Equal("worksBadly", risk.GetProperty("order").GetString());
        Assert.Equal("Iron Express, between Coal Mine and Steel Works", risk.GetProperty("where").GetString());
        Assert.Equal(["Iron Express", "Coal Mine", "Steel Works"], risk.GetProperty("names").EnumerateArray().Select(n => n.GetString()));
        Assert.Equal(100.5, risk.GetProperty("positionMetres").GetProperty("x").GetDouble());
        JsonElement trainLength = risk.GetProperty("numbers")[0];
        Assert.Equal("train length", trainLength.GetProperty("name").GetString());
        Assert.Equal(120.5, trainLength.GetProperty("value").GetDouble());
        Assert.Equal("m", trainLength.GetProperty("unit").GetString());
    }

    [Fact]
    public async Task Gives_no_ids_with_a_train_risk()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "train" });

        string text = page.GetRawText();
        Assert.DoesNotContain("track-7", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"t-1\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"s-2\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_trains_held_up_by_a_train_risk()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "train", ["kind"] = "trainStationOnAThroughLine" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("Iron Express, between Coal Mine and Steel Works, holding up Coal Runner", risk.GetProperty("where").GetString());
        Assert.Contains("Coal Runner", risk.GetProperty("names").EnumerateArray().Select(n => n.GetString()));
    }

    [Fact]
    public async Task Lists_the_train_risks_the_worst_order_first_each_once()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "train" });

        Assert.Equal(3, page.GetProperty("total").GetInt32());
        Assert.Equal(
            ["waitCycle", "longerThanItsPlatforms", "trainStationOnAThroughLine"],
            page.GetProperty("risks").EnumerateArray().Select(r => r.GetProperty("kind").GetString()));
        Assert.Equal("Coal Runner and Ore Hauler", page.GetProperty("risks")[0].GetProperty("where").GetString());
    }

    [Fact]
    public async Task Gives_twenty_risks_at_most_when_no_limit_is_given()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithManyTrainsTooLong(25));

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "train" });

        Assert.Equal(25, page.GetProperty("total").GetInt32());
        Assert.Equal(20, page.GetProperty("risks").GetArrayLength());
    }

    [Fact]
    public async Task Gives_as_many_risks_as_the_limit_asks()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "train", ["limit"] = 1 });

        Assert.Equal("waitCycle", Assert.Single(page.GetProperty("risks").EnumerateArray()).GetProperty("kind").GetString());
    }

    [Fact]
    public async Task Names_the_families_there_are_when_asked_for_one_that_is_not()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("list_design_risks", new() { ["family"] = "trains" });

        Assert.Contains("\"train\"", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_kinds_there_are_when_asked_for_one_that_is_not()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("list_design_risks", new() { ["family"] = "train", ["kind"] = "tooLong" });

        Assert.Contains("\"longerThanItsPlatforms\"", error, StringComparison.Ordinal);
        Assert.Contains("\"noPath\"", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_a_family_still_being_worked_out_should_be_asked_again()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksPending());

        string error = await server.CallFailingAsync("list_design_risks", new() { ["family"] = "train" });

        Assert.Contains("still being worked out. Ask again", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_the_reason_a_family_failed()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksFailed());

        string error = await server.CallFailingAsync("list_design_risks", new() { ["family"] = "train" });

        Assert.Contains("A track joins itself.", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sums_up_the_families_of_the_newest_snapshot_with_the_total_of_all_of_them()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement summary = await server.CallAsync("get_design_risks_summary");

        Assert.Equal(IronWorld.Newest, summary.GetProperty("snapshotId").GetString());
        Assert.Equal(
            ["pipe", "rail", "train", "vehiclePath", "vehicle", "drone"],
            summary.GetProperty("families").EnumerateArray().Select(family => family.GetProperty("family").GetString()));
        Assert.Equal(19, summary.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Sums_up_the_train_risks_of_the_newest_snapshot_per_kind_with_why_a_kind_was_not_checked()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement trains = await server.SummaryOfFamilyAsync("train");

        Assert.Equal("ready", trains.GetProperty("status").GetString());
        Assert.Equal(3, trains.GetProperty("total").GetInt32());
        JsonElement[] kinds = [.. trains.GetProperty("kinds").EnumerateArray()];
        Assert.Equal(8, kinds.Length);
        JsonElement waitCycle = kinds.Single(k => k.GetProperty("kind").GetString() == "waitCycle");
        Assert.Equal("Trains waiting for each other", waitCycle.GetProperty("title").GetString());
        Assert.Equal("canLock", waitCycle.GetProperty("order").GetString());
        Assert.Equal(1, waitCycle.GetProperty("count").GetInt32());
        Assert.Equal(
            "The snapshot doesn't say how long the cars are.",
            kinds.Single(k => k.GetProperty("kind").GetString() == "doesNotFitAfterPathSignal").GetProperty("notCheckedBecause").GetString());
    }

    [Fact]
    public async Task Sums_up_a_family_still_being_worked_out_without_failing()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksPending());

        JsonElement trains = await server.SummaryOfFamilyAsync("train");

        Assert.Equal("pending", trains.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Sums_up_a_family_that_failed_with_the_reason_without_failing()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksFailed());

        JsonElement trains = await server.SummaryOfFamilyAsync("train");

        Assert.Equal("failed", trains.GetProperty("status").GetString());
        Assert.Equal("A track joins itself.", trains.GetProperty("reason").GetString());
    }
}
