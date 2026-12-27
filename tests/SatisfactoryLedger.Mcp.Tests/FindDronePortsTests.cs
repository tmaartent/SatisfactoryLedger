using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class FindDronePortsTests
{
    [Fact]
    public async Task Finds_a_port_by_part_of_its_name_with_its_pairing_its_drones_and_who_queues_there()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_drone_ports", new() { ["name"] = "PORT 4" });

        Assert.Equal(1, found.GetProperty("total").GetInt32());
        JsonElement port = Assert.Single(found.GetProperty("matches").EnumerateArray());
        Assert.Equal("Port 4", port.GetProperty("name").GetString());
        Assert.Equal("Coal Port", port.GetProperty("pairedWith").GetString());
        Assert.Equal(812.5, port.GetProperty("flatDistanceMetres").GetDouble());
        Assert.True(port.GetProperty("refuels").GetBoolean());
        Assert.Equal(1, port.GetProperty("dronesBasedHere").GetInt32());
        Assert.Equal(["Oil Port"], port.GetProperty("dronesFlyingInFrom").EnumerateArray().Select(home => home.GetString()));
        JsonElement queueing = Assert.Single(port.GetProperty("queueing").EnumerateArray());
        Assert.Equal("Oil Port", queueing.GetProperty("droneFrom").GetString());
        Assert.Equal(75.5, queueing.GetProperty("seconds").GetDouble());
        Assert.DoesNotContain("drone-2", found.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("port-4", found.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_out_the_pairing_and_the_queue_of_a_port_that_has_none()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_drone_ports", new() { ["name"] = "Coal" });

        JsonElement port = found.GetProperty("matches")[0];
        Assert.False(port.TryGetProperty("pairedWith", out _));
        Assert.False(port.TryGetProperty("flatDistanceMetres", out _));
        Assert.False(port.TryGetProperty("queueing", out _));
        Assert.False(port.GetProperty("refuels").GetBoolean());
        Assert.Equal(0, port.GetProperty("dronesBasedHere").GetInt32());
        Assert.Equal(["Port 4"], port.GetProperty("dronesFlyingInFrom").EnumerateArray().Select(home => home.GetString()));
    }

    [Theory]
    [InlineData("Oil Port", "crowdedPort")]
    [InlineData("Coal Port", "crowdedPort", "nothingToCarry")]
    [InlineData("Port 4", "crowdedPort", "nothingToCarry")]
    public async Task Gives_the_risks_of_the_drones_based_at_a_port_or_flying_in_each_once(string name, params string[] kinds)
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_drone_ports", new() { ["name"] = name });

        JsonElement risks = found.GetProperty("matches")[0].GetProperty("risks");
        Assert.Equal(kinds, risks.EnumerateArray().Select(risk => risk.GetProperty("kind").GetString()));
        Assert.Equal("drone", risks[0].GetProperty("family").GetString());
        Assert.Equal(
            "Port 4, with the drones from Port 4 to Coal Port and from Oil Port to Port 4",
            risks[0].GetProperty("where").GetString());
    }

    [Fact]
    public async Task Gives_a_ports_own_risks_also_when_it_has_no_name()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_drone_ports", new() { ["name"] = "" });

        Assert.Equal(4, found.GetProperty("total").GetInt32());
        JsonElement port = Assert.Single(
            found.GetProperty("matches").EnumerateArray(), port => port.GetProperty("name").GetString() == "a port without a name");
        Assert.Equal("droneWithoutPairing", Assert.Single(port.GetProperty("risks").EnumerateArray()).GetProperty("kind").GetString());
    }

    [Fact]
    public async Task Says_which_kinds_of_drone_risk_were_not_checked_beside_the_ports()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_drone_ports", new() { ["name"] = "Coal Port" });

        JsonElement kind = Assert.Single(found.GetProperty("risksNotChecked").GetProperty("kinds").EnumerateArray());
        Assert.StartsWith("Not checked at Oil Port", kind.GetProperty("because").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stops_at_the_limit_and_says_how_many_ports_it_left_out()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_drone_ports", new() { ["name"] = "port", ["limit"] = 1 });

        Assert.Equal(3, found.GetProperty("total").GetInt32());
        Assert.Single(found.GetProperty("matches").EnumerateArray());
        Assert.StartsWith("2 more match:", found.GetProperty("leftOut").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_closest_ports_when_none_is_called_that()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("find_drone_ports", new() { ["name"] = "Cola Port" });

        Assert.Contains("No drone port is called \"Cola Port\". The closest names: Coal Port, ", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_why_there_are_no_ports_in_a_snapshot_whose_drones_were_not_read()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithDronesNotRead());

        string error = await server.CallFailingAsync("find_drone_ports", new() { ["name"] = "Port 4" });

        Assert.Contains("There's no drone port to look among. The snapshot doesn't hold its drones", error, StringComparison.Ordinal);
    }
}
