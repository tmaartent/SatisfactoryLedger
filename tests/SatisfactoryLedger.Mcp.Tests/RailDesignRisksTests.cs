using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class RailDesignRisksTests
{
    [Fact]
    public async Task Lists_a_rail_design_risk_in_the_one_shape_naming_its_nearest_station_and_the_distance()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "rail", ["kind"] = "deadEnd" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("rail", risk.GetProperty("family").GetString());
        Assert.Equal("A dead end", risk.GetProperty("title").GetString());
        Assert.Equal("stopsTrains", risk.GetProperty("order").GetString());
        Assert.Equal("A dead end 340 m from Coal Mine", risk.GetProperty("where").GetString());
        Assert.Equal(["Coal Mine"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(1250.25, risk.GetProperty("positionMetres").GetProperty("x").GetDouble());
        Assert.DoesNotContain("track-9", page.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_a_risk_sits_at_its_nearest_station_when_there_is_no_distance_between_them()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "rail", ["kind"] = "deadEndStation" });

        Assert.Equal("Dead-end station at Coal Mine", Assert.Single(page.GetProperty("risks").EnumerateArray()).GetProperty("where").GetString());
    }

    [Fact]
    public async Task Names_the_trains_a_rail_design_risk_concerns()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "rail", ["kind"] = "ringOfBlocks" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal(["Coal Mine", "Iron Express", "Coal Runner"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(3, risk.GetProperty("numbers")[0].GetProperty("value").GetDouble());
    }

    [Fact]
    public async Task Says_in_words_that_a_train_a_rail_design_risk_concerns_has_no_name()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithARailDesignRiskOfUnnamedTrains());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "rail" });

        Assert.Equal(
            ["a station without a name", "Iron Express", "a train without a name"],
            page.GetProperty("risks")[0].GetProperty("names").EnumerateArray().Select(name => name.GetString()));
    }

    [Fact]
    public async Task Lists_the_risks_on_unused_rail_networks_marked_when_asked_for_and_by_position_when_there_is_no_station()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "rail", ["includeUnused"] = true });

        Assert.Equal(4, page.GetProperty("total").GetInt32());
        JsonElement unused = Assert.Single(page.GetProperty("risks").EnumerateArray(), risk => risk.TryGetProperty("unused", out _));
        Assert.True(unused.GetProperty("unused").GetBoolean());
        Assert.Equal("A dead end at x 1250 m, y -30 m, z 4 m", unused.GetProperty("where").GetString());
        Assert.Empty(unused.GetProperty("names").EnumerateArray());
    }

    [Fact]
    public async Task Sums_up_the_rail_design_risks_per_kind_and_counts_those_left_out_on_unused_networks()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement rails = await server.SummaryOfFamilyAsync("rail");

        Assert.Equal("ready", rails.GetProperty("status").GetString());
        Assert.Equal(3, rails.GetProperty("total").GetInt32());
        Assert.Equal(1, rails.GetProperty("unusedLeftOut").GetInt32());
        JsonElement deadEnds = rails.GetProperty("kinds")[0];
        Assert.Equal("A dead end", deadEnds.GetProperty("title").GetString());
        Assert.Equal("stopsTrains", deadEnds.GetProperty("order").GetString());
        Assert.Equal(1, deadEnds.GetProperty("count").GetInt32());
    }
}
