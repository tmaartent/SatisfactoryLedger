using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class VehicleRisksTests
{
    [Fact]
    public async Task Lists_a_vehicle_risk_once_in_the_one_shape_naming_the_vehicles_and_the_stops_they_run_between()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "vehicle", ["kind"] = "stationUnreachable" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("vehicle", risk.GetProperty("family").GetString());
        Assert.Equal("Station unreachable", risk.GetProperty("title").GetString());
        Assert.Equal("stopsTheVehicle", risk.GetProperty("order").GetString());
        Assert.Equal("Coal Truck and Plate Tractor, between Coal Yard and Steel Yard", risk.GetProperty("where").GetString());
        Assert.Equal(["Coal Truck", "Plate Tractor", "Coal Yard", "Steel Yard"], risk.GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal(90.5, risk.GetProperty("positionMetres").GetProperty("x").GetDouble());
        Assert.DoesNotContain("v-1", page.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("station-1", page.GetRawText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("noFuelOnTheRoute", "Coal Truck, on its route along Coal Yard and Steel Yard")]
    [InlineData("waitCycleAtIntersections", "Coal Truck and Plate Tractor, waiting at Coal Yard and Steel Yard")]
    [InlineData("stationOnThroughPath", "Coal Truck, at Steel Yard, holding up Plate Tractor")]
    [InlineData("notEnoughStations", "A vehicle without a name, at a stop without a truck station")]
    public async Task Says_where_each_kind_of_vehicle_risk_sits(string kind, string where)
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "vehicle", ["kind"] = kind });

        Assert.Equal(where, Assert.Single(page.GetProperty("risks").EnumerateArray()).GetProperty("where").GetString());
    }

    [Fact]
    public async Task Gives_the_fuel_a_stop_needs_and_what_its_belts_could_bring()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement page = await server.CallAsync("list_design_risks", new() { ["family"] = "vehicle", ["kind"] = "fuelStopCantKeepUp" });

        JsonElement risk = Assert.Single(page.GetProperty("risks").EnumerateArray());
        Assert.Equal("Coal Truck, refuelling with Coal at Coal Yard", risk.GetProperty("where").GetString());
        Assert.Equal(
            [("needed", 7.5, "items/min"), ("the belts could bring", 3, "items/min")],
            risk.GetProperty("numbers").EnumerateArray().Select(number =>
                (number.GetProperty("name").GetString(), number.GetProperty("value").GetDouble(), number.GetProperty("unit").GetString())));
    }

    [Fact]
    public async Task Sums_up_the_vehicle_risks_each_once_with_why_a_kind_was_not_checked()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement vehicles = await server.SummaryOfFamilyAsync("vehicle");

        Assert.Equal("ready", vehicles.GetProperty("status").GetString());
        Assert.Equal(6, vehicles.GetProperty("total").GetInt32());
        JsonElement fuelStops = vehicles.GetProperty("kinds")[3];
        Assert.Equal("Fuel stop can't keep up", fuelStops.GetProperty("title").GetString());
        Assert.StartsWith("Not checked at Oil Yard", fuelStops.GetProperty("notCheckedBecause").GetString(), StringComparison.Ordinal);
    }
}
