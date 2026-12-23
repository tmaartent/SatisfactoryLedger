using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldVehiclesApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Snapshot> ImportTruckTestWorldAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        return await _client.ImportSaveAsync(WorldClient.TruckTestWorld);
    }

    private async Task<SnapshotDocument> DocumentOfAsync(Guid id)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var snapshot = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().LoadSnapshotAsync(id, TestContext.Current.CancellationToken);
        return snapshot!.Value.Document;
    }

    private static StoredResult OutdatedVehicles(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Vehicles, Status = AnalysisStatus.Ready, Version = VehiclePathsResult.CurrentVersion - 1, Content = "{}",
    };

    [Fact]
    public async Task After_an_import_the_vehicles_are_worked_out_in_the_background_and_answered_as_worked_out_on_request()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode vehicles = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.True(vehicles["holdsVehiclePaths"]!.GetValue<bool>());
        Assert.Equal(28, vehicles["vehicles"]!.AsArray().Count);
        Assert.Null(vehicles["vehicleRisksNotCheckedBecause"]);
        Assert.Equal(
            ["notEnoughStations", "stationUnreachable", "noFuelOnTheRoute", "incompatibleStation", "waitCycleAtIntersections", "stationOnThroughPath"],
            vehicles["vehicleRiskKinds"]!.AsArray().Select(kind => kind!["kind"]!.GetValue<string>()));
        Assert.All(vehicles["vehicleRiskKinds"]!.AsArray(), kind => Assert.Null(kind!["notCheckedBecause"]));
        JsonNode wrong = Assert.Single(vehicles["vehicles"]!.AsArray(), vehicle => vehicle!["name"]!.GetValue<string>() == "E1 Wrong")!;
        Assert.Equal((2, "notEnoughStations"), (wrong["riskCount"]!.GetValue<int>(), wrong["risks"]![0]!["kind"]!.GetValue<string>()));
        VehiclePathsResult onRequest = VehiclePathsResult.Compute(VehiclePathsDocument.From(await DocumentOfAsync(snapshot.Id)));
        var json = api.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        Assert.True(JsonNode.DeepEquals(System.Text.Json.JsonSerializer.SerializeToNode(VehiclesResponse.From(onRequest), json), vehicles));
    }

    [Fact]
    public async Task The_vehicle_path_design_risks_are_answered_from_the_stored_vehicles()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicle-path-design-risks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode report = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Null(report["notCheckedBecause"]);
        Assert.Equal(["stationOffThePaths", "deadEnd"], report["kinds"]!.AsArray().Select(kind => kind!["kind"]!.GetValue<string>()));
        Assert.Contains(report["risks"]!.AsArray(), risk => risk!["station"]?.GetValue<string>() == "E1 BUILT BEFORE");
        Assert.Contains(report["risks"]!.AsArray(), risk => risk!["way"]?.GetValue<string>() == "onlyArrive");
    }

    [Fact]
    public async Task The_vehicles_are_stored_as_a_kind_of_their_own_with_their_version()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        StoredResult stored = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .SingleAsync(result => result.SnapshotId == snapshot.Id && result.Kind == ResultKind.Vehicles, TestContext.Current.CancellationToken);
        Assert.Equal((AnalysisStatus.Ready, VehiclePathsResult.CurrentVersion), (stored.Status, stored.Version));
        Assert.NotNull(stored.Duration);
    }

    [Fact]
    public async Task While_the_vehicles_are_pending_the_api_says_so_with_202()
    {
        Snapshot imported = await ImportTruckTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid pending = await api.CopyWithResultsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Vehicles));

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/vehicles", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("pending", body["status"]!.GetValue<string>());
        HttpResponseMessage risks = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/vehicle-path-design-risks", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, risks.StatusCode);
    }

    [Fact]
    public async Task A_failure_the_vehicles_job_sends_back_is_a_problem_with_its_reason()
    {
        Snapshot imported = await ImportTruckTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid pending = await api.CopyWithResultsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Vehicles));

        HttpResponseMessage stored = await _client.PutAsJsonAsync(
            $"/internal/world/snapshots/{pending}/vehicles/failure", new { error = "A path looped into itself" }, TestContext.Current.CancellationToken);
        HttpResponseMessage vehicles = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/vehicles", TestContext.Current.CancellationToken);
        HttpResponseMessage risks = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/vehicle-path-design-risks", TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.InternalServerError), (stored.StatusCode, vehicles.StatusCode));
        Assert.Equal(HttpStatusCode.InternalServerError, risks.StatusCode);
        JsonNode problem = (await vehicles.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal(("World.VehiclesFailed", "A path looped into itself"), (problem["code"]!.GetValue<string>(), problem["detail"]!.GetValue<string>()));
    }

    [Fact]
    public async Task A_snapshot_without_vehicle_paths_answers_that_its_vehicles_werent_read()
    {
        Snapshot imported = await ImportTruckTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        string withoutPaths = VehiclePathsResult.Compute(new VehiclePathsDocument(VehiclePathsDocument.CurrentVersion, null)).ToJson();
        Guid old = await api.CopyWithResultsAsync(imported.Id, id => new StoredResult
        {
            SnapshotId = id, Kind = ResultKind.Vehicles, Status = AnalysisStatus.Ready, Version = VehiclePathsResult.CurrentVersion, Content = withoutPaths,
        });

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{old}/vehicles", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal((false, 0), (body["holdsVehiclePaths"]!.GetValue<bool>(), body["vehicles"]!.AsArray().Count));
        Assert.Equal("The snapshot doesn't hold the vehicle paths: import the save again to check this.", body["vehicleRisksNotCheckedBecause"]!.GetValue<string>());
        JsonNode report = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{old}/vehicle-path-design-risks", TestContext.Current.CancellationToken))!;
        Assert.Equal("The snapshot doesn't hold the vehicle paths: import the save again to check this.", report["notCheckedBecause"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_vehicle_paths_document_is_not_served_again_once_the_vehicles_are_current()
    {
        Snapshot imported = await ImportTruckTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, OutdatedVehicles);

        HttpResponseMessage current = await _client.GetAsync($"/internal/world/snapshots/{imported.Id}/vehicle-paths-document", TestContext.Current.CancellationToken);
        HttpResponseMessage toWorkOut = await _client.GetAsync($"/internal/world/snapshots/{outdated}/vehicle-paths-document", TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (current.StatusCode, toWorkOut.StatusCode));
    }

    [Fact]
    public async Task At_startup_every_snapshot_with_vehicles_missing_or_outdated_is_worked_out_again()
    {
        Snapshot imported = await ImportTruckTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, OutdatedVehicles);

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        List<Guid> toAnalyse = await AnalysisRequeue.ToAnalyseAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>(), TestContext.Current.CancellationToken);

        Assert.Equal([outdated], toAnalyse);
    }
}
