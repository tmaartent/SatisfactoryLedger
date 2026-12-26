using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class PipeRisksTests
{
    [Fact]
    public async Task Lists_a_pipe_risk_in_the_one_shape_naming_the_piece_and_the_machines_on_its_network()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "pipe", ["kind"] = "pumpWithoutPower" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("pipe", risk.GetProperty("family").GetString());
        Assert.Equal("pumpWithoutPower", risk.GetProperty("kind").GetString());
        Assert.Equal("A pump without power", risk.GetProperty("title").GetString());
        Assert.Equal("Pipeline Pump Mk.1, on the pipe network of Coal-Powered Generator ×2 and Water Extractor", risk.GetProperty("where").GetString());
        Assert.Equal(
            ["Pipeline Pump Mk.1", "Coal-Powered Generator", "Water Extractor"],
            risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(12.5, risk.GetProperty("positionMetres").GetProperty("x").GetDouble());
        JsonElement number = Assert.Single(risk.GetProperty("numbers").EnumerateArray());
        Assert.Equal("pipes only unpowered pumps lift", number.GetProperty("name").GetString());
        Assert.Equal(6, number.GetProperty("value").GetDouble());
        Assert.False(risk.TryGetProperty("unused", out _));
    }

    [Fact]
    public async Task Lists_the_pipe_risks_in_the_order_of_their_kinds_without_those_on_unconnected_networks()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "pipe" });

        Assert.Equal(2, page.GetProperty("total").GetInt32());
        Assert.Equal(
            ["pumpWithoutPower", "pumpThatLiftsNothing"],
            page.GetProperty("risks").EnumerateArray().Select(risk => risk.GetProperty("kind").GetString()));
    }

    [Fact]
    public async Task Lists_the_risks_on_unconnected_networks_marked_when_asked_for()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "pipe", ["includeUnused"] = true });

        Assert.Equal(3, page.GetProperty("total").GetInt32());
        JsonElement unconnected = Assert.Single(page.GetProperty("risks").EnumerateArray(), risk => risk.TryGetProperty("unused", out _));
        Assert.True(unconnected.GetProperty("unused").GetBoolean());
        Assert.Equal("Fluid Buffer, on a pipe network with no machines", unconnected.GetProperty("where").GetString());
    }

    [Fact]
    public async Task Sums_up_the_pipe_risks_per_kind_and_counts_those_left_out_on_unconnected_networks()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement pipes = await server.SummaryOfFamilyAsync("pipe");

        Assert.Equal("ready", pipes.GetProperty("status").GetString());
        Assert.Equal(2, pipes.GetProperty("total").GetInt32());
        Assert.Equal(1, pipes.GetProperty("unusedLeftOut").GetInt32());
        JsonElement[] kinds = [.. pipes.GetProperty("kinds").EnumerateArray()];
        Assert.Equal(1, kinds.Single(kind => kind.GetProperty("kind").GetString() == "pumpWithoutPower").GetProperty("count").GetInt32());
        Assert.Equal(0, kinds.Single(kind => kind.GetProperty("kind").GetString() == "bufferTooHighToFill").GetProperty("count").GetInt32());
        Assert.Equal(
            "The snapshot doesn't say which way its valves point.",
            kinds.Single(kind => kind.GetProperty("kind").GetString() == "valveBuiltBackwards").GetProperty("notCheckedBecause").GetString());
    }

    [Fact]
    public async Task Calls_a_piece_a_pipe_piece_when_its_id_does_not_say_which_building_it_is()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithAPipeRiskOn("piece-7"));

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "pipe" });

        Assert.StartsWith("Pipe piece, on", Assert.Single(page.GetProperty("risks").EnumerateArray()).GetProperty("where").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("piece-7", page.GetRawText(), StringComparison.Ordinal);
    }
}
