using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class DroneRisksTests
{
    [Fact]
    public async Task Lists_a_drone_risk_in_the_one_shape_naming_the_home_port_and_the_port_flown_to()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "drone", ["kind"] = "nothingToCarry" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("drone", risk.GetProperty("family").GetString());
        Assert.Equal("Nothing to carry", risk.GetProperty("title").GetString());
        Assert.Equal("delaysOrWastes", risk.GetProperty("order").GetString());
        Assert.Equal("Port 4, with the drone from Port 4 to Coal Port", risk.GetProperty("where").GetString());
        Assert.Equal(["Port 4", "Coal Port"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(400.5, risk.GetProperty("positionMetres").GetProperty("x").GetDouble());
        Assert.DoesNotContain("port-4", page.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("drone-1", page.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_every_flight_that_uses_a_crowded_port_with_its_numbers()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "drone", ["kind"] = "crowdedPort" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("Port 4, with the drones from Port 4 to Coal Port and from Oil Port to Port 4", risk.GetProperty("where").GetString());
        Assert.Equal(["Port 4", "Coal Port", "Oil Port"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        JsonElement busy = risk.GetProperty("numbers")[1];
        Assert.Equal("dock busy", busy.GetProperty("name").GetString());
        Assert.Equal(130.5, busy.GetProperty("value").GetDouble());
        Assert.Equal("%", busy.GetProperty("unit").GetString());
    }

    [Fact]
    public async Task Names_the_port_alone_for_a_risk_of_no_flight_and_says_when_it_has_no_name()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "drone", ["kind"] = "droneWithoutPairing" });

        Assert.Equal("A port without a name", Assert.Single(page.GetProperty("risks").EnumerateArray()).GetProperty("where").GetString());
    }

    [Fact]
    public async Task Sums_up_the_drone_risks_with_the_port_a_kind_was_not_checked_at()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement drones = await server.SummaryOfFamilyAsync("drone");

        Assert.Equal("ready", drones.GetProperty("status").GetString());
        Assert.Equal(3, drones.GetProperty("total").GetInt32());
        JsonElement crowded = drones.GetProperty("kinds")[1];
        Assert.Equal("Crowded port", crowded.GetProperty("title").GetString());
        Assert.Equal(1, crowded.GetProperty("count").GetInt32());
        Assert.Equal("Not checked at Oil Port: no fuel is known for the drone from Oil Port.", crowded.GetProperty("notCheckedBecause").GetString());
    }

    [Fact]
    public async Task Says_why_no_drone_risk_was_checked_in_a_snapshot_whose_drones_were_not_read()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithDronesNotRead());

        JsonElement drones = await server.SummaryOfFamilyAsync("drone");

        Assert.Equal(0, drones.GetProperty("total").GetInt32());
        Assert.StartsWith("The snapshot doesn't hold its drones", drones.GetProperty("notCheckedBecause").GetString(), StringComparison.Ordinal);
    }
}
