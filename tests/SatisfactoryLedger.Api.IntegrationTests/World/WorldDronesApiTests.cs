using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldDronesApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private const string HandBuiltDrones = "Fixtures/HandBuiltDrones.json";

    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Snapshot> ImportWorkedOutAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);
        await _client.WaitUntilEverythingIsWorkedOutAsync(snapshot.Id);
        return snapshot;
    }

    private static StoredResult Ready(Guid id, string content) => new()
    {
        SnapshotId = id, Kind = ResultKind.Drones, Status = AnalysisStatus.Ready, Version = DronesResult.CurrentVersion, Content = content,
    };

    private static StoredResult Outdated(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Drones, Status = AnalysisStatus.Ready, Version = DronesResult.CurrentVersion - 1, Content = "{}",
    };

    private async Task<JsonNode> DronesOfAsync(Guid id) =>
        (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{id}/drones", TestContext.Current.CancellationToken))!;

    [Fact]
    public async Task After_an_import_the_drones_are_worked_out_in_the_background_and_stored_as_a_kind_of_their_own()
    {
        Snapshot snapshot = await ImportWorkedOutAsync();

        JsonNode drones = await DronesOfAsync(snapshot.Id);

        Assert.True(drones["holdsDrones"]!.GetValue<bool>());
        Assert.Empty(drones["drones"]!.AsArray());
        Assert.NotEmpty(drones["ports"]!.AsArray());
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        StoredResult stored = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .SingleAsync(result => result.SnapshotId == snapshot.Id && result.Kind == ResultKind.Drones, TestContext.Current.CancellationToken);
        Assert.Equal((AnalysisStatus.Ready, DronesResult.CurrentVersion), (stored.Status, stored.Version));
        Assert.NotNull(stored.Duration);
    }

    [Fact]
    public async Task The_drones_are_answered_from_the_stored_row_while_the_flow_analysis_is_still_pending()
    {
        Snapshot imported = await ImportWorkedOutAsync();
        string content = await File.ReadAllTextAsync(HandBuiltDrones, TestContext.Current.CancellationToken);
        Guid copy = await api.CopyWithResultsAsync(imported.Id, id => Ready(id, content), id => StoredResult.PendingFor(id, ResultKind.Analysis));

        JsonNode answer = await DronesOfAsync(copy);

        Assert.Equal(["copper's drone", "iron's drone", "steel's drone", "zinc's drone", "nameless's drone"], answer["drones"]!.AsArray().Select(drone => drone!["id"]!.GetValue<string>()));
        JsonNode queueing = answer["drones"]![0]!;
        Assert.Equal(
            ("Copper Outpost", "Iron Hub", 100),
            (queueing["home"]!["name"]!.GetValue<string>(), queueing["pairedWith"]!["name"]!.GetValue<string>(), queueing["pairedWith"]!["position"]!["x"]!.GetValue<double>()));
        Assert.Equal(("Iron Hub", 594.96), (queueing["queueing"]!["port"]!["name"]!.GetValue<string>(), queueing["queueing"]!["seconds"]!.GetValue<double>()));
        Assert.Null(answer["drones"]![1]!["pairedWith"]);
        Assert.Equal(
            [("iron", null, null), ("spare", "Copper Outpost", 1_000)],
            answer["ports"]!.AsArray()
                .Select(port => (Id: port!["id"]?.GetValue<string>(), PairedWith: port["pairedWith"]?["name"]?.GetValue<string>(), Metres: port["flatDistanceMetres"]?.GetValue<double>()))
                .Where(port => port.Id is "iron" or "spare"));
        Assert.Equal(6, answer["ports"]!.AsArray().Count);
        JsonNode iron = answer["ports"]![1]!;
        Assert.Equal(("Iron Hub", 100.0, 200.0, 3.0), (iron["name"]!.GetValue<string>(), iron["position"]!["x"]!.GetValue<double>(), iron["position"]!["y"]!.GetValue<double>(), iron["position"]!["z"]!.GetValue<double>()));
        Assert.Equal(
            ["copper", "steel", "zinc"],
            answer["ports"]!.AsArray().Where(port => port!["canRefuel"]!.GetValue<bool>()).Select(port => port!["id"]?.GetValue<string>()));
        JsonNode risk = answer["risks"]![queueing["riskIndexes"]![0]!.GetValue<int>()]!;
        Assert.Equal(("portWithoutPower", "Iron Hub"), (risk["kind"]!.GetValue<string>(), risk["port"]!["name"]!.GetValue<string>()));
        JsonNode crowded = Assert.Single(answer["risks"]!.AsArray(), found => found!["kind"]!.GetValue<string>() == "crowdedPort")!;
        Assert.Equal(
            [("drones", 4, null), ("dock busy, at least", 118.9, "%")],
            crowded["numbers"]!.AsArray().Select(number => (number!["name"]!.GetValue<string>(), number["value"]!.GetValue<double>(), number["unit"]?.GetValue<string>())));
        Assert.Equal([0, 1], answer["ports"]!.AsArray().Single(port => port!["id"]?.GetValue<string>() == "iron")!["riskIndexes"]!.AsArray().Select(index => index!.GetValue<int>()));
        Assert.Equal(
            [
                ("Port without power", "stopsTheDrone", 1),
                ("Drone without a pairing", "stopsTheDrone", 1),
                ("Pairing without a drone", "stopsTheDrone", 1),
                ("No fuel at either port", "stopsItLater", 1),
                ("Crowded port", "delaysOrWastes", 1),
                ("Nothing to carry", "delaysOrWastes", 1),
            ],
            answer["riskKinds"]!.AsArray().Select(kind => (kind!["title"]!.GetValue<string>(), kind["order"]!.GetValue<string>(), kind["count"]!.GetValue<int>())));
    }

    [Fact]
    public async Task While_the_drones_are_pending_the_api_says_so_with_202()
    {
        Snapshot imported = await ImportWorkedOutAsync();
        Guid pending = await api.CopyWithResultsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Drones));

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/drones", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("pending", body["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_failure_the_drones_job_sends_back_is_a_problem_with_its_reason()
    {
        Snapshot imported = await ImportWorkedOutAsync();
        Guid pending = await api.CopyWithResultsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Drones));

        HttpResponseMessage stored = await _client.PutAsJsonAsync(
            $"/internal/world/snapshots/{pending}/drones/failure", new { error = "The layout holds no drone port hub" }, TestContext.Current.CancellationToken);
        HttpResponseMessage drones = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/drones", TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.InternalServerError), (stored.StatusCode, drones.StatusCode));
        JsonNode problem = (await drones.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal(("World.DronesFailed", "The layout holds no drone port hub"), (problem["code"]!.GetValue<string>(), problem["detail"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_snapshot_from_before_drones_were_read_answers_so_and_one_without_drones_that_it_has_none(bool wereRead)
    {
        Snapshot imported = await ImportWorkedOutAsync();
        var document = new DronesDocument(DronesDocument.CurrentVersion, wereRead ? new DroneLayoutDocument([], []) : null);
        Guid copy = await api.CopyWithResultsAsync(imported.Id, id => Ready(id, DronesResult.Compute(document).ToJson()));

        JsonNode answer = await DronesOfAsync(copy);

        Assert.Equal(wereRead, answer["holdsDrones"]!.GetValue<bool>());
        Assert.Empty(answer["drones"]!.AsArray());
        Assert.Empty(answer["ports"]!.AsArray());
        Assert.Equal(!wereRead, answer["risksNotCheckedBecause"] is not null);
    }

    [Fact]
    public async Task Outdated_drones_are_worked_out_again_at_startup_and_current_ones_not()
    {
        Snapshot imported = await ImportWorkedOutAsync();
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, Outdated);

        HttpResponseMessage current = await _client.GetAsync($"/internal/world/snapshots/{imported.Id}/drones-document", TestContext.Current.CancellationToken);
        HttpResponseMessage toWorkOut = await _client.GetAsync($"/internal/world/snapshots/{outdated}/drones-document", TestContext.Current.CancellationToken);
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        List<Guid> toAnalyse = await AnalysisRequeue.ToAnalyseAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>(), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (current.StatusCode, toWorkOut.StatusCode));
        Assert.Equal([outdated], toAnalyse);
    }
}
