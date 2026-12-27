using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;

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

        JsonNode report = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

        JsonNode pump = report["risks"]!.AsArray().Single(risk => risk!["kind"]!.GetValue<string>() == "pumpWithoutPower")!;
        Assert.NotNull(pump["position"]!["x"]);
        Assert.StartsWith("Build_PipelinePump", pump["pieceClassName"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(2, pump["machines"]!.AsArray().Count);
        Assert.False(pump["unused"]!.GetValue<bool>());
        JsonNode kind = report["kinds"]!.AsArray().Single(kind => kind!["kind"]!.GetValue<string>() == "pumpWithoutPower")!;
        Assert.Equal(
            ("A pump without power", "Pipeline Manual, pp. 5, 7", "stopsTheFlow", 1),
            (kind["title"]!.GetValue<string>(), kind["source"]!.GetValue<string>(), kind["order"]!.GetValue<string>(), kind["count"]!.GetValue<int>()));
        Assert.EndsWith("/Pipeline_Manual.pdf", kind["sourceUrl"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Null(kind["notCheckedBecause"]);
    }

    [Fact]
    [Trait("Rule", "BR-A24")]
    public async Task The_kinds_and_the_risks_come_in_the_kinds_order_what_stops_the_flow_first()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        await _client.ImportResourceNodesAsync();
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

        List<JsonNode> kinds = [.. report["kinds"]!.AsArray().Select(kind => kind!)];
        Assert.Equal(["stopsTheFlow", "canStopAMachineLater", "worksBadly", "needless"], kinds.Select(kind => kind["order"]!.GetValue<string>()).Distinct());
        Assert.Equal(
            kinds.Where(kind => kind["count"]!.GetValue<int>() > 0).Select(kind => kind["kind"]!.GetValue<string>()),
            report["risks"]!.AsArray().Select(risk => risk!["kind"]!.GetValue<string>()).Distinct());
    }

    [Fact]
    [Trait("Rule", "BR-A25")]
    public async Task The_design_risks_answer_has_the_risks_and_their_kinds_only_with_a_needless_pump_among_them()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

        Assert.Equal(["risks", "kinds"], report.AsObject().Select(member => member.Key));
        JsonNode pump = report["risks"]!.AsArray().Single(risk => risk!["kind"]!.GetValue<string>() == "pumpThatLiftsNothing")!;
        Assert.NotNull(pump["position"]!["x"]);
        Assert.Equal("m", pump["numbers"]![0]!["unit"]!.GetValue<string>());
        JsonNode kind = report["kinds"]!.AsArray().Single(kind => kind!["kind"]!.GetValue<string>() == "pumpThatLiftsNothing")!;
        Assert.Equal(
            ("A pump that lifts nothing", "Pipeline Manual, p. 7", "needless", 1),
            (kind["title"]!.GetValue<string>(), kind["source"]!.GetValue<string>(), kind["order"]!.GetValue<string>(), kind["count"]!.GetValue<int>()));
    }

    [Fact]
    public async Task Every_kind_hits_on_the_pipe_test_world_where_it_is_built_wrong()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        await _client.ImportResourceNodesAsync();
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

        List<JsonNode> kinds = [.. report["kinds"]!.AsArray().Select(kind => kind!).Where(kind => kind["kind"]!.GetValue<string>() != "pumpOnAGasLine")];
        Assert.Equal(15, kinds.Count);
        Assert.All(kinds, kind => Assert.True(kind!["count"]!.GetValue<int>() > 0 && kind["notCheckedBecause"] is null, kind["kind"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Every_design_risk_says_where_it_is()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        JsonNode report = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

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
    public async Task A_kind_the_snapshot_lacks_the_facts_for_says_why_it_is_not_checked()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);
        Guid withoutGases = await StoredWithoutGasesAsync(snapshot.Id);

        JsonNode report = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{withoutGases}/design-risks");

        List<JsonNode> notChecked = [.. report["kinds"]!.AsArray().Select(kind => kind!).Where(kind => kind["notCheckedBecause"] is not null)];
        Assert.Equal(
            [
                "bufferOnAGasLine", "bufferTooHighToFill", "buffersInARow", "feedPipeBelowTheInput", "fullLineWithNoLoopBack", "machinesPastAHeapServedLast", "nearTheLimit",
                "pumpOnAGasLine", "pumpThatLiftsNothing", "pumpWithoutPower", "secondaryOutputFedBack", "secondaryOutputNotAtTheBottom", "shortOfHeadLift",
            ],
            notChecked.Select(kind => kind["kind"]!.GetValue<string>()).Order(StringComparer.Ordinal));
        Assert.All(notChecked, kind => Assert.Contains("gases", kind["notCheckedBecause"]!.GetValue<string>(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_unknown_snapshot_has_no_design_risks()
    {
        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{Guid.NewGuid()}/design-risks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<Guid> StoredWithoutGasesAsync(Guid original)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        StoredSnapshot source = await db.Snapshots.AsNoTracking().SingleAsync(snapshot => snapshot.Id == original, TestContext.Current.CancellationToken);
        var copy = new StoredSnapshot
        {
            Id = Guid.CreateVersion7(), SessionName = source.SessionName, GameBuild = source.GameBuild, SavedAt = source.SavedAt,
            ImportedAt = source.ImportedAt, Counts = source.Counts, UnknownRecipes = source.UnknownRecipes, Unsupported = source.Unsupported,
            Content = (SnapshotDocument.FromJson(source.Content) with { Gases = null }).ToJson(),
        };
        db.Snapshots.Add(copy);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return copy.Id;
    }
}
