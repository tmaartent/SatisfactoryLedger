using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class FindVehiclesTests
{
    [Fact]
    public async Task Finds_a_vehicle_by_part_of_its_name_with_its_route_fuel_and_round_trip()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_vehicles", new() { ["name"] = "coal t" });

        Assert.Equal(1, found.GetProperty("total").GetInt32());
        JsonElement vehicle = Assert.Single(found.GetProperty("matches").EnumerateArray());
        Assert.Equal("Coal Truck", vehicle.GetProperty("name").GetString());
        Assert.Equal("Truck", vehicle.GetProperty("type").GetString());
        Assert.Equal("Coal", vehicle.GetProperty("fuel").GetString());
        Assert.Equal(["Coal Yard"], vehicle.GetProperty("refuelsAt").EnumerateArray().Select(station => station.GetString()));
        Assert.Equal(95.5, vehicle.GetProperty("roundTripSeconds").GetDouble());
        Assert.False(vehicle.TryGetProperty("error", out _));
        Assert.Equal(["Coal Yard", "Steel Yard"], vehicle.GetProperty("stops").EnumerateArray().Select(stop => stop.GetString()));
        Assert.Equal(
            [("Coal Yard", "Steel Yard", 310.5), ("Steel Yard", "Coal Yard", 290)],
            vehicle.GetProperty("legs").EnumerateArray().Select(leg =>
                (leg.GetProperty("from").GetString(), leg.GetProperty("to").GetString(), leg.GetProperty("lengthMetres").GetDouble())));
        Assert.DoesNotContain("path-9", found.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("station-1", found.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_the_error_the_game_shows_and_why_a_vehicle_cannot_drive_a_leg()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_vehicles", new() { ["name"] = "Plate Tractor" });

        JsonElement vehicle = found.GetProperty("matches")[0];
        Assert.Equal("Unable to reach station", vehicle.GetProperty("error").GetString());
        Assert.False(vehicle.TryGetProperty("fuel", out _));
        Assert.False(vehicle.TryGetProperty("roundTripSeconds", out _));
        Assert.Equal(
            [
                ("Coal Yard", "Steel Yard", "no path"),
                ("Steel Yard", "a stop without a truck station", "two routes of equal length, so not predicted"),
            ],
            vehicle.GetProperty("cannotDrive").EnumerateArray().Select(leg =>
                (leg.GetProperty("from").GetString(), leg.GetProperty("to").GetString(), leg.GetProperty("why").GetString())));
        JsonElement back = Assert.Single(vehicle.GetProperty("legs").EnumerateArray());
        Assert.Equal("a stop without a truck station", back.GetProperty("from").GetString());
        Assert.Equal("Coal Yard", back.GetProperty("to").GetString());
    }

    [Fact]
    public async Task Gives_a_vehicles_risks_in_the_one_shape_the_worst_first()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_vehicles", new() { ["name"] = "Plate Tractor" });

        JsonElement risks = found.GetProperty("matches")[0].GetProperty("risks");
        Assert.Equal(
            [
                "Coal Truck and Plate Tractor, between Coal Yard and Steel Yard",
                "Coal Truck and Plate Tractor, waiting at Coal Yard and Steel Yard",
                "Coal Truck, at Steel Yard, holding up Plate Tractor",
            ],
            risks.EnumerateArray().Select(risk => risk.GetProperty("where").GetString()));
        Assert.Equal("vehicle", risks[0].GetProperty("family").GetString());
        Assert.Equal("stopsTheVehicle", risks[0].GetProperty("order").GetString());
    }

    [Fact]
    public async Task Says_which_kinds_of_vehicle_risk_were_not_checked_beside_the_vehicles()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_vehicles", new() { ["name"] = "Coal Truck" });

        JsonElement kind = Assert.Single(found.GetProperty("risksNotChecked").GetProperty("kinds").EnumerateArray());
        Assert.StartsWith("Not checked at Oil Yard", kind.GetProperty("because").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stops_at_the_limit_and_says_how_many_vehicles_it_left_out()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement found = await server.CallAsync("find_vehicles", new() { ["name"] = "tr", ["limit"] = 1 });

        Assert.Equal(2, found.GetProperty("total").GetInt32());
        Assert.Single(found.GetProperty("matches").EnumerateArray());
        Assert.StartsWith("1 more matches", found.GetProperty("leftOut").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_closest_vehicles_when_none_is_called_that()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("find_vehicles", new() { ["name"] = "Plate Tracktor" });

        Assert.Contains("No vehicle is called \"Plate Tracktor\". The closest names: Plate Tractor, Coal Truck.", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_how_to_get_the_vehicles_when_none_has_a_name()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.WithOnlyUnnamedVehicles());

        string error = await server.CallFailingAsync("find_vehicles", new() { ["name"] = "Truck" });
        JsonElement all = await server.CallAsync("find_vehicles", new() { ["name"] = "" });

        Assert.Contains("No vehicle has a name. Ask with an empty name to get them all.", error, StringComparison.Ordinal);
        Assert.Equal(
            ["a vehicle without a name", "a vehicle without a name"],
            all.GetProperty("matches").EnumerateArray().Select(vehicle => vehicle.GetProperty("name").GetString()));
    }
}
