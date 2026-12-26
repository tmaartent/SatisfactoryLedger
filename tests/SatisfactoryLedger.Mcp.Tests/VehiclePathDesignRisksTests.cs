using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class VehiclePathDesignRisksTests
{
    [Fact]
    public async Task Lists_a_vehicle_path_design_risk_in_the_one_shape_naming_its_nearest_truck_station_and_the_distance()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "vehiclePath", ["kind"] = "deadEnd" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("vehiclePath", risk.GetProperty("family").GetString());
        Assert.Equal("Dead end", risk.GetProperty("title").GetString());
        Assert.Equal("stopsVehicles", risk.GetProperty("order").GetString());
        Assert.Equal("Dead end 120 m from Coal Yard", risk.GetProperty("where").GetString());
        Assert.Equal(["Coal Yard"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(60, risk.GetProperty("positionMetres").GetProperty("x").GetDouble());
        Assert.DoesNotContain("node-9", page.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("path-9", page.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_truck_station_that_stands_off_the_paths()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "vehiclePath", ["kind"] = "stationOffThePaths" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("Station off the paths at Depot", risk.GetProperty("where").GetString());
        Assert.Equal(["Depot"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(12.5, risk.GetProperty("numbers")[0].GetProperty("value").GetDouble());
    }

    [Fact]
    public async Task Lists_the_risks_on_unused_vehicle_path_networks_marked_when_asked_for_and_by_position_when_there_is_no_station()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "vehiclePath", ["includeUnused"] = true });

        Assert.Equal(3, page.GetProperty("total").GetInt32());
        JsonElement unused = Assert.Single(page.GetProperty("risks").EnumerateArray(), risk => risk.TryGetProperty("unused", out _));
        Assert.True(unused.GetProperty("unused").GetBoolean());
        Assert.Equal("Dead end at x 60 m, y 70 m, z 8 m", unused.GetProperty("where").GetString());
    }

    [Fact]
    public async Task Sums_up_the_vehicle_path_design_risks_and_counts_those_left_out_on_unused_networks()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement paths = await server.SummaryOfFamilyAsync("vehiclePath");

        Assert.Equal("ready", paths.GetProperty("status").GetString());
        Assert.Equal(2, paths.GetProperty("total").GetInt32());
        Assert.Equal(1, paths.GetProperty("unusedLeftOut").GetInt32());
        Assert.Equal([1, 1], paths.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetProperty("count").GetInt32()));
    }
}
