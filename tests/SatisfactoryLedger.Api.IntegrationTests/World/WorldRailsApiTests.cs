using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldRailsApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Snapshot> ImportTestWorldAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        return await _client.ImportSaveAsync(WorldClient.TestWorld);
    }

    private Task<Guid> CopyWithRailsAsync(Guid original, Func<Guid, StoredResult> railsFor) => api.CopyWithResultsAsync(original, railsFor);

    private async Task<SnapshotDocument> DocumentOfAsync(Guid id)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var snapshot = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().LoadSnapshotAsync(id, TestContext.Current.CancellationToken);
        return snapshot!.Value.Document;
    }

    private static StoredResult FailedRails(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Rails, Status = AnalysisStatus.Failed, Version = RailsResult.CurrentVersion, Error = "A track bent backwards",
    };

    private static StoredResult OutdatedRails(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Rails, Status = AnalysisStatus.Ready, Version = RailsResult.CurrentVersion - 1, Content = "{}",
    };

    [Fact]
    public async Task After_an_import_the_rails_are_worked_out_in_the_background_and_answered_as_worked_out_on_request()
    {
        Snapshot snapshot = await ImportTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rails");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode rails = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.True(rails["holdsRails"]!.GetValue<bool>());
        Assert.Equal(4, rails["tracks"]!.AsArray().Count);
        RailsResult onRequest = RailsResult.Compute(SatisfactoryLedger.World.Contracts.Rails.RailsDocument.From(await DocumentOfAsync(snapshot.Id)));
        var json = api.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        Assert.True(JsonNode.DeepEquals(System.Text.Json.JsonSerializer.SerializeToNode(RailsResponse.From(onRequest), json), rails));
    }

    [Fact]
    public async Task A_risk_of_several_trains_is_answered_once_and_each_of_its_trains_points_at_it()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.RailTestWorld);

        JsonNode rails = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rails");

        JsonArray risks = rails["trainRisks"]!.AsArray();
        Assert.Equal(rails["trainRiskKinds"]!.AsArray().Sum(kind => kind!["count"]!.GetValue<int>()), risks.Count);
        int[] shared = [.. Enumerable.Range(0, risks.Count).Where(index => risks[index]!["trains"]!.AsArray().Count > 1)];
        Assert.NotEmpty(shared);
        Assert.All(shared, index => Assert.Equal(
            risks[index]!["trains"]!.AsArray().Select(id => id!.GetValue<string>()).Order(),
            rails["trains"]!.AsArray()
                .Where(train => train!["riskIndexes"]!.AsArray().Any(pointedAt => pointedAt!.GetValue<int>() == index))
                .Select(train => train!["id"]!.GetValue<string>()).Order()));
        Assert.All(rails["trains"]!.AsArray(), train => Assert.Equal((null, null), (train!["risks"], train["riskCount"])));
    }

    [Fact]
    public async Task A_leg_a_train_cant_drive_as_predicted_says_why_in_words_beside_the_code()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.RailTestWorld);

        JsonNode rails = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rails");

        JsonNode[] legs = [.. rails["trains"]!.AsArray().SelectMany(train => train!["legs"]!.AsArray()).Select(leg => leg!)];
        Assert.Equal(
            [(null, null), ("stationUnreachableWithSignals", "station unreachable with signals: there is a way, but the signals don't let the train take it")],
            legs.Select(leg => (leg["problem"]?.GetValue<string>(), leg["problemText"]?.GetValue<string>())).Distinct().Order());
        Assert.Equal(
            [
                ("equalRoutes", "two routes of equal length, so not predicted"),
                ("invalidLocomotivePlacement", "invalid locomotive placement: the train can't drive itself"),
                ("noWay", "no path"),
            ],
            rails["trains"]!.AsArray().SelectMany(train => train!["unpredictableLegs"]!.AsArray())
                .Select(leg => (leg!["why"]!.GetValue<string>(), leg["whyText"]?.GetValue<string>())).Distinct().Order());
    }

    [Fact]
    public async Task After_an_import_the_rail_design_risks_are_answered_from_the_stored_rails()
    {
        Snapshot snapshot = await ImportTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rail-design-risks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode risks = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.NotEmpty(risks["kinds"]!.AsArray());
    }

    [Fact]
    public async Task A_rail_design_risk_names_its_nearest_station_and_how_far_it_is()
    {
        Snapshot snapshot = await ImportTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rail-design-risks");

        JsonNode risks = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        JsonNode nearest = risks["risks"]![0]!["nearestStation"]!;
        Assert.Equal(("Skövde", 8.0), (nearest["name"]!.GetValue<string>(), nearest["metres"]!.GetValue<double>()));
    }

    [Fact]
    public async Task The_rails_are_stored_apart_from_the_analysis_with_their_version()
    {
        Snapshot snapshot = await ImportTestWorldAsync();

        await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rails");

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        StoredResult stored = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .SingleAsync(result => result.SnapshotId == snapshot.Id && result.Kind == ResultKind.Rails, TestContext.Current.CancellationToken);
        Assert.Equal((AnalysisStatus.Ready, RailsResult.CurrentVersion), (stored.Status, stored.Version));
        Assert.NotNull(stored.Duration);
        Assert.NotNull(stored.ComputedAt);
    }

    [Theory]
    [InlineData("rails")]
    [InlineData("rail-design-risks")]
    public async Task While_the_rails_are_pending_the_api_says_so_with_202(string answer)
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid pending = await CopyWithRailsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Rails));

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/{answer}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("pending", body["status"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("rails")]
    [InlineData("rail-design-risks")]
    public async Task Failed_rails_are_a_problem_with_their_reason_while_the_analysis_is_unaffected(string answer)
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid failed = await CopyWithRailsAsync(imported.Id, FailedRails);

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{failed}/{answer}", TestContext.Current.CancellationToken);
        HttpResponseMessage analysis = await _client.GetAsync($"/api/v1/world/snapshots/{failed}/analysis", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        JsonNode problem = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal(("World.RailsFailed", "A track bent backwards"), (problem["code"]!.GetValue<string>(), problem["detail"]!.GetValue<string>()));
        Assert.Equal(HttpStatusCode.OK, analysis.StatusCode);
    }

    [Fact]
    public async Task A_failure_the_rails_job_sends_back_is_answered_with_its_reason()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid pending = await CopyWithRailsAsync(imported.Id, id => StoredResult.PendingFor(id, ResultKind.Rails));

        HttpResponseMessage stored = await _client.PutAsJsonAsync(
            $"/internal/world/snapshots/{pending}/rails/failure", new { error = "The service ran out of patience" }, TestContext.Current.CancellationToken);
        HttpResponseMessage rails = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/rails", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, stored.StatusCode);
        JsonNode problem = (await rails.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("The service ran out of patience", problem["detail"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_rails_document_is_not_served_again_once_the_rails_are_current()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await CopyWithRailsAsync(imported.Id, OutdatedRails);

        HttpResponseMessage current = await _client.GetAsync($"/internal/world/snapshots/{imported.Id}/rails-document", TestContext.Current.CancellationToken);
        HttpResponseMessage toWorkOut = await _client.GetAsync($"/internal/world/snapshots/{outdated}/rails-document", TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (current.StatusCode, toWorkOut.StatusCode));
    }

    [Fact]
    public async Task A_version_1_rail_result_is_worked_out_again_on_its_first_view_with_every_risk_checked()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await CopyWithRailsAsync(imported.Id, id => new StoredResult
        {
            SnapshotId = id, Kind = ResultKind.Rails, Status = AnalysisStatus.Ready, Version = 1, Content = """{"version":1,"holdsRails":true,"trainRisksNotChecked":[]}""",
        });

        HttpResponseMessage firstView = await _client.GetAsync($"/api/v1/world/snapshots/{outdated}/rails", TestContext.Current.CancellationToken);
        HttpResponseMessage rails = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{outdated}/rails");
        HttpResponseMessage designRisks = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{outdated}/rail-design-risks");

        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.OK, HttpStatusCode.OK), (firstView.StatusCode, rails.StatusCode, designRisks.StatusCode));
        JsonNode railsBody = (await rails.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        JsonNode designRisksBody = (await designRisks.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal((null, null), (railsBody["trainRisksNotCheckedBecause"], designRisksBody["notCheckedBecause"]));
        Assert.NotEmpty(railsBody["trainRiskKinds"]!.AsArray());
    }

    [Fact]
    public async Task An_unknown_snapshot_has_no_rails()
    {
        HttpResponseMessage rails = await _client.GetAsync($"/api/v1/world/snapshots/{Guid.NewGuid()}/rails", TestContext.Current.CancellationToken);
        HttpResponseMessage document = await _client.GetAsync($"/internal/world/snapshots/{Guid.NewGuid()}/rails-document", TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (rails.StatusCode, document.StatusCode));
    }

    [Fact]
    public async Task At_startup_every_snapshot_with_rails_missing_failed_or_outdated_is_worked_out_again()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await CopyWithRailsAsync(imported.Id, OutdatedRails);
        Guid failed = await CopyWithRailsAsync(imported.Id, FailedRails);

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        List<Guid> toAnalyse = await AnalysisRequeue.ToAnalyseAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>(), TestContext.Current.CancellationToken);

        Assert.Equal(new HashSet<Guid> { outdated, failed }, toAnalyse.ToHashSet());
    }

    [Fact]
    public async Task An_API_that_starts_with_rails_to_work_out_has_them_worked_out()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await CopyWithRailsAsync(imported.Id, OutdatedRails);
        Guid failed = await CopyWithRailsAsync(imported.Id, FailedRails);

        await using WebApplicationFactory<Program> restarted = api.WithWebHostBuilder(_ => { });
        restarted.CreateClient();

        await WaitUntilCurrentAsync(outdated, failed);
    }

    private async Task WaitUntilCurrentAsync(params Guid[] snapshots)
    {
        DateTime giveUp = DateTime.UtcNow.AddMinutes(1);
        while (DateTime.UtcNow < giveUp)
        {
            await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
            List<StoredResult> rails = await db.Results.AsNoTracking()
                .Where(result => snapshots.Contains(result.SnapshotId) && result.Kind == ResultKind.Rails).ToListAsync(TestContext.Current.CancellationToken);
            if (rails.Count == snapshots.Length && rails.All(result => result.IsCurrent))
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The rails weren't worked out again within a minute");
    }
}
