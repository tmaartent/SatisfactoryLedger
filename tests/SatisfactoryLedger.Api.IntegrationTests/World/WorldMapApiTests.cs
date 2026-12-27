using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldMapApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_map_of_a_snapshot_has_its_machines_and_providers_where_they_stand()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        await _client.ImportResourceNodesAsync();
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);

        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/map", TestContext.Current.CancellationToken))!;

        Assert.Equal(5, map["machines"]!.AsArray().Count);
        JsonNode miner = map["providers"]!.AsArray()
            .Single(provider => provider!["id"]!.GetValue<string>().EndsWith("Build_MinerMk1_C_2147339296", StringComparison.Ordinal))!;
        Assert.Equal("Desc_OreIron_C", miner["resource"]!.GetValue<string>());
        Assert.NotNull(miner["position"]!["x"]);
    }

    [Fact]
    public async Task The_map_has_each_belt_with_its_curve()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);

        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/map", TestContext.Current.CancellationToken))!;

        JsonNode belt = map["conveyors"]!.AsArray()
            .Single(conveyor => conveyor!["id"]!.GetValue<string>().EndsWith("Build_ConveyorBeltMk1_C_2147303056", StringComparison.Ordinal))!;
        Assert.Equal("belt", belt["kind"]!.GetValue<string>());
        Assert.Equal(8, belt["curve"]!.AsArray().Count);
        Assert.NotNull(belt["curve"]![0]!["leaveTangent"]!["x"]);
        Assert.Equal(7, belt["contents"]!["Desc_OreIron_C"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task The_map_has_the_tracks_while_the_rails_are_still_being_worked_out()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot imported = await _client.ImportSaveAsync(WorldClient.TestWorld);
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid pending = await api.CopyWithResultsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Rails));

        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{pending}/map", TestContext.Current.CancellationToken))!;

        Assert.Equal(4, map["rails"]!["tracks"]!.AsArray().Count);
        Assert.NotNull(map["rails"]!["tracks"]![0]!["curve"]![0]!["location"]!["x"]);
        Assert.Single(map["rails"]!["stations"]!.AsArray());
    }

    [Fact]
    public async Task The_map_names_the_vehicle_types_a_path_is_judged_for_and_those_that_stop_at_a_truck_station()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TruckTestWorld);

        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/map", TestContext.Current.CancellationToken))!;

        Assert.Equal(
            [("explorer", "Explorer"), ("factoryCart", "Factory cart"), ("tractor", "Tractor"), ("truck", "Truck")],
            map["vehiclePaths"]!.AsArray().SelectMany(path => path!["verdicts"]!.AsArray())
                .Select(verdict => (verdict!["vehicle"]!.GetValue<string>(), verdict["vehicleTypeName"]?.GetValue<string>())).Distinct().Order());
        Assert.Contains(
            ("fluidTruck", "Fluid truck"),
            map["truckStations"]!.AsArray().SelectMany(station => station!["vehicles"]!.AsArray())
                .Select(vehicle => (vehicle!["type"]!.GetValue<string>(), vehicle["typeName"]?.GetValue<string>())));
    }

    [Fact]
    public async Task The_map_is_compressed_for_a_browser_that_takes_it()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/world/snapshots/{snapshot.Id}/map");
        request.Headers.AcceptEncoding.ParseAdd("gzip");

        HttpResponseMessage response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(["gzip"], response.Content.Headers.ContentEncoding);
    }

    [Fact]
    public async Task An_unknown_snapshot_has_no_map()
    {
        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{Guid.NewGuid()}/map", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
