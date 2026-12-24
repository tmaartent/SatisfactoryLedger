using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldAnalysisStorageTests(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Snapshot> ImportTestWorldAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        return await _client.ImportSaveAsync(WorldClient.TestWorld);
    }

    private Task<Guid> CopyWithAnalysisAsync(Guid original, AnalysisStatus status, int version = AnalysisDocument.CurrentVersion, string? content = null, string? error = null) =>
        api.CopyWithResultsAsync(original, id => new StoredResult
        {
            SnapshotId = id, Kind = ResultKind.Analysis, Status = status, Version = version, Content = content, Error = error,
        });

    [Fact]
    public async Task A_new_snapshot_says_its_analysis_is_pending()
    {
        Snapshot snapshot = await ImportTestWorldAsync();

        Assert.Equal("pending", snapshot.Analysis);
    }

    [Fact]
    public async Task The_analysis_is_computed_in_the_background_and_stored_with_its_version()
    {
        Snapshot snapshot = await ImportTestWorldAsync();

        await _client.WaitForAnalysisAsync(snapshot.Id);

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        StoredResult stored = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .SingleAsync(result => result.SnapshotId == snapshot.Id && result.Kind == ResultKind.Analysis, TestContext.Current.CancellationToken);
        Assert.Equal((AnalysisStatus.Ready, AnalysisDocument.CurrentVersion), (stored.Status, stored.Version));
        Assert.NotNull(stored.Content);
        Assert.NotNull(stored.Duration);
    }

    [Fact]
    public async Task While_the_analysis_is_pending_the_api_says_so_with_202()
    {
        Snapshot imported = await ImportTestWorldAsync();
        Guid pending = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Pending);

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/analysis", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("pending", body["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_failed_analysis_is_a_problem_with_its_reason()
    {
        Snapshot imported = await ImportTestWorldAsync();
        Guid failed = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Failed, error: "Something went wrong");

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{failed}/analysis", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        JsonNode problem = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal(("World.AnalysisFailed", "Something went wrong"), (problem["code"]!.GetValue<string>(), problem["detail"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Two_reads_of_an_outdated_analysis_ask_for_it_once()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Ready, AnalysisDocument.CurrentVersion - 1, "{}");

        HttpResponseMessage first = await _client.GetAsync($"/api/v1/world/snapshots/{outdated}/analysis", TestContext.Current.CancellationToken);
        await _client.GetAsync($"/api/v1/world/snapshots/{outdated}/analysis", TestContext.Current.CancellationToken);
        await WaitUntilCurrentAsync(outdated);

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(1, api.TimesAsked($"/internal/world/snapshots/{outdated}/flow-network"));
    }

    [Fact]
    public async Task At_startup_every_snapshot_without_a_current_analysis_is_analysed_again()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid outdated = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Ready, AnalysisDocument.CurrentVersion - 1, "{}");
        Guid failed = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Failed, version: 0, error: "Restart");

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        List<Guid> toAnalyse = await AnalysisRequeue.ToAnalyseAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>(), TestContext.Current.CancellationToken);

        Assert.Equal(new HashSet<Guid> { outdated, failed }, toAnalyse.ToHashSet());
    }

    [Fact]
    public async Task An_API_that_starts_with_snapshots_to_analyse_keeps_running_and_has_them_analysed()
    {
        Snapshot imported = await ImportTestWorldAsync();
        await _client.WaitForAnalysisAsync(imported.Id);
        Guid outdated = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Ready, AnalysisDocument.CurrentVersion - 1, "{}");
        Guid failed = await CopyWithAnalysisAsync(imported.Id, AnalysisStatus.Failed, version: 0, error: "Restart");

        await using WebApplicationFactory<Program> restarted = api.WithWebHostBuilder(_ => { });
        HttpClient client = restarted.CreateClient();

        await WaitUntilCurrentAsync(outdated, failed);
        HttpResponseMessage stillRunning = await client.GetAsync("/api/v1/world/snapshots", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, stillRunning.StatusCode);
    }

    private async Task WaitUntilCurrentAsync(params Guid[] snapshots)
    {
        DateTime giveUp = DateTime.UtcNow.AddMinutes(1);
        while (DateTime.UtcNow < giveUp)
        {
            await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
            List<StoredResult> analyses = await db.Results.AsNoTracking()
                .Where(result => result.Kind == ResultKind.Analysis && snapshots.Contains(result.SnapshotId)).ToListAsync(TestContext.Current.CancellationToken);
            if (analyses.Count == snapshots.Length && analyses.All(analysis => analysis.IsCurrent))
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The snapshots weren't analysed again within a minute");
    }
}
