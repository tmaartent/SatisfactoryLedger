using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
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

    private async Task StoreTheFlowAsync(Guid id, AnalysisStatus status, string? content = null, string? error = null)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .Where(result => result.SnapshotId == id && result.Kind == ResultKind.Analysis)
            .ExecuteUpdateAsync(
                analysis => analysis.SetProperty(stored => stored.Status, status).SetProperty(stored => stored.Content, content).SetProperty(stored => stored.Error, error),
                TestContext.Current.CancellationToken);
    }

    private async Task<AnalysisDocument> FlowOfAsync(Guid id)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        StoredResult stored = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .SingleAsync(result => result.SnapshotId == id && result.Kind == ResultKind.Analysis, TestContext.Current.CancellationToken);
        return AnalysisDocument.FromJson(stored.Content!);
    }

    private static JsonNode FuelStops(JsonNode vehicles) =>
        Assert.Single(vehicles["vehicleRiskKinds"]!.AsArray(), kind => kind!["kind"]!.GetValue<string>() == "fuelStopCantKeepUp")!;

    private static IEnumerable<JsonNode> RisksOf(JsonNode vehicle, JsonNode answer) =>
        (vehicle["riskIndexes"]?.AsArray() ?? []).Select(index => answer["vehicleRisks"]![index!.GetValue<int>()]!);

    private static IEnumerable<string> VehiclesPointingAt(int risk, JsonNode answer) =>
        answer["vehicles"]!.AsArray()
            .Where(vehicle => (vehicle!["riskIndexes"]?.AsArray() ?? []).Any(index => index!.GetValue<int>() == risk))
            .Select(vehicle => vehicle!["id"]!.GetValue<string>());

    private static StoredResult OutdatedVehicles(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Vehicles, Status = AnalysisStatus.Ready, Version = VehiclePathsResult.CurrentVersion - 1, Content = "{}",
    };

    [Fact]
    public async Task After_an_import_the_vehicles_are_worked_out_in_the_background_and_answered_as_worked_out_on_request()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();
        await _client.WaitForAnalysisAsync(snapshot.Id);

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode vehicles = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.True(vehicles["holdsVehiclePaths"]!.GetValue<bool>());
        Assert.Equal(28, vehicles["vehicles"]!.AsArray().Count);
        Assert.Null(vehicles["vehicleRisksNotCheckedBecause"]);
        Assert.Equal(
            ["notEnoughStations", "stationUnreachable", "noFuelOnTheRoute", "incompatibleStation", "fuelStopCantKeepUp", "waitCycleAtIntersections", "stationOnThroughPath"],
            vehicles["vehicleRiskKinds"]!.AsArray().Select(kind => kind!["kind"]!.GetValue<string>()));
        Assert.All(
            vehicles["vehicleRiskKinds"]!.AsArray().Where(kind => kind!["kind"]!.GetValue<string>() != "fuelStopCantKeepUp"),
            kind => Assert.Null(kind!["notCheckedBecause"]));
        Assert.Equal(0, FuelStops(vehicles)["count"]!.GetValue<int>());
        Assert.StartsWith("Not checked at B1 WRONG IN LOOP 1", FuelStops(vehicles)["notCheckedBecause"]!.GetValue<string>(), StringComparison.Ordinal);
        JsonNode wrong = Assert.Single(vehicles["vehicles"]!.AsArray(), vehicle => vehicle!["name"]!.GetValue<string>() == "E1 Wrong")!;
        Assert.Equal(["notEnoughStations", "noFuelOnTheRoute"], RisksOf(wrong, vehicles).Select(risk => risk["kind"]!.GetValue<string>()));
        VehiclePathsResult onRequest = VehiclePathsResult.Compute(VehiclePathsDocument.From(await DocumentOfAsync(snapshot.Id)))
            .WithTheFlow(await FlowOfAsync(snapshot.Id), error: null);
        var json = api.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        Assert.True(JsonNode.DeepEquals(System.Text.Json.JsonSerializer.SerializeToNode(VehiclesResponse.From(onRequest), json), vehicles));
    }

    [Fact]
    public async Task A_risk_of_several_vehicles_is_answered_once_and_each_of_its_vehicles_points_at_it()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        JsonNode vehicles = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        JsonArray risks = vehicles["vehicleRisks"]?.AsArray() ?? [];
        Assert.Equal(vehicles["vehicleRiskKinds"]!.AsArray().Sum(kind => kind!["count"]!.GetValue<int>()), risks.Count);
        int[] shared = [.. Enumerable.Range(0, risks.Count).Where(index => risks[index]!["vehicles"]!.AsArray().Count > 1)];
        Assert.NotEmpty(shared);
        Assert.All(shared, index => Assert.Equal(
            risks[index]!["vehicles"]!.AsArray().Select(id => id!.GetValue<string>()).Order(),
            VehiclesPointingAt(index, vehicles).Order()));
        Assert.All(vehicles["vehicles"]!.AsArray(), vehicle => Assert.Equal((null, null), (vehicle!["risks"], vehicle["riskCount"])));
    }

    [Fact]
    public async Task A_vehicles_stops_and_the_stops_of_its_risks_name_their_truck_station()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        JsonNode vehicles = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        JsonNode f1 = Assert.Single(vehicles["vehicles"]!.AsArray(), vehicle => vehicle!["name"]!.GetValue<string>() == "f1")!;
        Assert.Equal(["f1 coal fuel limited", "far off station"], f1["stops"]!.AsArray().Select(stop => stop!["name"]!.GetValue<string>()));
        Assert.All(f1["stops"]!.AsArray(), stop => Assert.False(stop!["fluid"]!.GetValue<bool>()));
        Assert.Equal(
            [("f1 coal fuel limited", "far off station"), ("far off station", "f1 coal fuel limited")],
            f1["legs"]!.AsArray().Select(leg => (leg!["from"]!["name"]!.GetValue<string>(), leg["to"]!["name"]!.GetValue<string>())));
        JsonNode unreachable = Assert.Single(
            vehicles["vehicleRisks"]!.AsArray(),
            risk => risk!["kind"]!.GetValue<string>() == "stationUnreachable" && risk["stop"]!["name"]!.GetValue<string>() == "E2 Wrong In")!;
        Assert.Equal("E2 Wrong Out", unreachable["from"]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_vehicles_type_and_why_it_cant_drive_a_leg_come_in_words_beside_the_code()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        JsonNode vehicles = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        Assert.Equal(
            [("explorer", "Explorer"), ("factoryCart", "Factory cart"), ("fluidTruck", "Fluid truck"), ("tractor", "Tractor"), ("truck", "Truck")],
            vehicles["vehicles"]!.AsArray()
                .Select(vehicle => (vehicle!["type"]!.GetValue<string>(), vehicle["typeName"]?.GetValue<string>())).Distinct().Order());
        Assert.Equal(
            [(null, null), ("noWay", "no path")],
            vehicles["vehicles"]!.AsArray().SelectMany(vehicle => vehicle!["legs"]!.AsArray())
                .Select(leg => (leg!["problem"]?.GetValue<string>(), leg["problemText"]?.GetValue<string>())).Distinct().Order());
    }

    [Fact]
    public async Task A_fuel_stop_whose_belts_bring_too_little_shows_its_need_and_each_vehicles_share()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(snapshot.Id);
        const string station = "Persistent_Level:PersistentLevel.Build_TruckStation_C_2147245028";
        AnalysisDocument flow = await FlowOfAsync(snapshot.Id);
        AnalysisDocument starved = flow with
        {
            CouldBring = flow.CouldBring.ToDictionary(entry => entry.Key, entry => entry.Key == station
                ? new CouldBringDocument(new Dictionary<string, double> { ["Desc_PackagedIonizedFuel_C"] = 0.05 })
                : entry.Value),
        };
        await StoreTheFlowAsync(snapshot.Id, AnalysisStatus.Ready, starved.ToJson());

        JsonNode vehicles = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        Assert.Equal(1, FuelStops(vehicles)["count"]!.GetValue<int>());
        JsonNode risk = Assert.Single(
            vehicles["vehicleRisks"]!.AsArray(),
            risk => risk!["kind"]!.GetValue<string>() == "fuelStopCantKeepUp")!;
        Assert.Equal(station, risk["sitsAt"]!.GetValue<string>());
        JsonNode stop = risk["fuelStop"]!;
        Assert.Equal("Desc_PackagedIonizedFuel_C", stop["fuel"]!.GetValue<string>());
        Assert.Equal([0.1259, 0.05], risk["numbers"]!.AsArray().Select(number => number!["value"]!.GetValue<double>()));
        Assert.Equal(risk["vehicles"]!.AsArray().Select(vehicle => vehicle!.GetValue<string>()), VehiclesPointingAt(vehicles["vehicleRisks"]!.AsArray().IndexOf(risk), vehicles));
        Assert.Equal(risk["vehicles"]!.AsArray().Select(vehicle => vehicle!.GetValue<string>()), stop["shares"]!.AsArray().Select(share => share!["vehicle"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData(null, "Not checked: the flow analysis is still being worked out.")]
    [InlineData("The flow never settled", "Not checked: the flow analysis failed. The flow never settled")]
    public async Task Without_the_flow_analysis_only_the_fuel_stops_arent_checked(string? error, string because)
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(snapshot.Id);
        await StoreTheFlowAsync(snapshot.Id, error is null ? AnalysisStatus.Pending : AnalysisStatus.Failed, error: error);

        JsonNode vehicles = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicles");

        Assert.Equal(because, FuelStops(vehicles)["notCheckedBecause"]!.GetValue<string>());
        Assert.Equal(error is null, vehicles["flowAnalysisPending"]!.GetValue<bool>());
        JsonNode notEnough = Assert.Single(vehicles["vehicleRiskKinds"]!.AsArray(), kind => kind!["kind"]!.GetValue<string>() == "notEnoughStations")!;
        Assert.Null(notEnough["notCheckedBecause"]);
        Assert.True(notEnough["count"]!.GetValue<int>() > 0);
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
    public async Task A_vehicle_path_design_risk_names_its_nearest_station_and_how_far_it_is()
    {
        Snapshot snapshot = await ImportTruckTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/vehicle-path-design-risks");

        JsonNode report = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Contains(
            ("E2 Wrong Out", 15.3),
            report["risks"]!.AsArray()
                .Select(risk => risk!["nearestStation"])
                .OfType<JsonNode>()
                .Select(nearest => (nearest["name"]!.GetValue<string>(), nearest["metres"]!.GetValue<double>())));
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
