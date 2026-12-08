using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldDesignRiskApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_design_risks_of_a_snapshot_say_each_kind_and_where_each_risk_is()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/design-risks", TestContext.Current.CancellationToken))!;

        JsonNode pump = report["risks"]!.AsArray().Single(risk => risk!["kind"]!.GetValue<string>() == "pumpWithoutPower")!;
        Assert.NotNull(pump["position"]!["x"]);
        Assert.Equal(2, pump["machines"]!.AsArray().Count);
        Assert.False(pump["unconnected"]!.GetValue<bool>());
        JsonNode kind = report["kinds"]!.AsArray().Single(kind => kind!["kind"]!.GetValue<string>() == "pumpWithoutPower")!;
        Assert.Equal(("A pump without power", "pp. 5, 7", 1, true), (kind["title"]!.GetValue<string>(), kind["pages"]!.GetValue<string>(), kind["count"]!.GetValue<int>(), kind["checked"]!.GetValue<bool>()));
    }

    [Fact]
    public async Task Every_kind_hits_on_the_pipe_test_world_where_it_is_built_wrong()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        await _client.ImportResourceNodesAsync();
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/design-risks", TestContext.Current.CancellationToken))!;

        JsonArray kinds = report["kinds"]!.AsArray();
        Assert.Equal(12, kinds.Count);
        Assert.All(kinds, kind => Assert.True(kind!["count"]!.GetValue<int>() > 0 && kind["checked"]!.GetValue<bool>(), kind["kind"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Every_design_risk_says_where_it_is()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/design-risks", TestContext.Current.CancellationToken))!;

        Assert.All(report["risks"]!.AsArray(), risk => Assert.NotNull(risk!["position"]?["x"]));
    }

    [Fact]
    public async Task The_contract_says_every_design_risk_has_a_position()
    {
        JsonNode openApi = (await _client.GetFromJsonAsync<JsonNode>("/openapi/v1.json", TestContext.Current.CancellationToken))!;

        JsonNode position = openApi["components"]!["schemas"]!["DesignRiskResponse"]!["properties"]!["position"]!;
        Assert.Equal("#/components/schemas/DesignRiskPosition", position["$ref"]?.GetValue<string>());
    }

    [Fact]
    public async Task The_contract_says_a_risk_without_a_placement_once_not_twice()
    {
        JsonNode openApi = (await _client.GetFromJsonAsync<JsonNode>("/openapi/v1.json", TestContext.Current.CancellationToken))!;

        JsonArray placements = openApi["components"]!["schemas"]!["SecondaryOutputPlacement"]!["enum"]!.AsArray();
        Assert.Equal(["comesLast", "sharesEvenly"], placements.Select(placement => placement?.GetValue<string>()));
    }

    [Fact]
    public async Task An_unknown_snapshot_has_no_design_risks()
    {
        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{Guid.NewGuid()}/design-risks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
