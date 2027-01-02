using System.Net;
using System.Text;

using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Arrangement;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class ArrangementRequeueTests(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();
    private Snapshot _snapshot = null!;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await _client.ImportAsync(CatalogClient.GameFile);
        _snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Guid> SeedRunAsync(ArrangementRunStatus status, int computes = 0, Guid? snapshot = null)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        var run = new StoredArrangement
        {
            Id = Guid.CreateVersion7(),
            World = "Development",
            SnapshotId = snapshot ?? _snapshot.Id,
            PlotWidthMetres = 8,
            PlotDepthMetres = 8,
            RoadXMetres = 0,
            RoadYMetres = 0,
            Together = 1,
            SpotWeight = 1,
            CeilingMetres = 4,
            Seconds = 60,
            RequestedAt = DateTimeOffset.UtcNow,
            Status = status,
            Computes = computes,
            Error = status == ArrangementRunStatus.Failed ? "Something went wrong" : null,
        };
        db.Arrangements.Add(run);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return run.Id;
    }

    private async Task<List<Guid>> StartAsync()
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        List<Guid> asked = await ArrangementRequeue.ToRequeueAsync(db, DateTimeOffset.UtcNow, TestContext.Current.CancellationToken);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return asked;
    }

    private async Task WithFactoriesAsync()
    {
        await _client.WaitForAnalysisAsync(_snapshot.Id);
        (await _client.DefineFactoryAsync("Development", "Smelting", WorldClient.IronPlateMachines[1])).EnsureSuccessStatusCode();
        (await _client.DefineFactoryAsync("Development", "Plates", WorldClient.IronPlateMachines[0])).EnsureSuccessStatusCode();
    }

    private async Task<HttpStatusCode> FetchProblemAsync(Guid id)
    {
        using HttpResponseMessage response = await _client.GetAsync(
            new Uri($"/internal/world/arrangements/{id}/problem", UriKind.Relative), TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private async Task<ArrangementSummary> RunAsync(Guid id) =>
        (await _client.GetAsync<Arrangement>($"/api/v1/world/arrangements/{id}")).Summary;

    [Fact]
    public async Task At_startup_every_pending_run_is_asked_for_again_and_ready_or_failed_runs_are_left_alone()
    {
        Guid pending = await SeedRunAsync(ArrangementRunStatus.Pending);
        Guid ready = await SeedRunAsync(ArrangementRunStatus.Ready);
        Guid failed = await SeedRunAsync(ArrangementRunStatus.Failed);

        List<Guid> asked = await StartAsync();

        Assert.Equal([pending], asked);
        (string, string?)[] runs = [.. new[] { await RunAsync(pending), await RunAsync(ready), await RunAsync(failed) }.Select(run => (run.Status, run.Error))];
        Assert.Equal([("pending", null), ("ready", null), ("failed", "Something went wrong")], runs);
    }

    [Fact]
    public async Task At_startup_a_pending_run_already_computed_twice_fails_as_interrupted_twice_and_is_not_asked_for()
    {
        Guid computedTwice = await SeedRunAsync(ArrangementRunStatus.Pending, computes: 2);

        List<Guid> asked = await StartAsync();

        Assert.Empty(asked);
        ArrangementSummary run = await RunAsync(computedTwice);
        Assert.Equal("failed", run.Status);
        Assert.StartsWith("Interrupted twice", run.Error);
    }

    [Fact]
    public async Task A_run_computed_again_after_a_startup_and_pending_at_the_next_fails_as_interrupted_twice()
    {
        await WithFactoriesAsync();
        Guid pending = await SeedRunAsync(ArrangementRunStatus.Pending, computes: 1);

        List<Guid> first = await StartAsync();
        HttpStatusCode fetched = await FetchProblemAsync(pending);
        List<Guid> second = await StartAsync();

        Assert.Equal([pending], first);
        Assert.Equal(HttpStatusCode.OK, fetched);
        Assert.Empty(second);
        Assert.StartsWith("Interrupted twice", (await RunAsync(pending)).Error);
    }

    [Fact]
    public async Task Every_problem_fetch_counts_as_a_compute_and_a_third_fails_the_run_as_interrupted_twice()
    {
        await WithFactoriesAsync();
        Guid pending = await SeedRunAsync(ArrangementRunStatus.Pending);

        HttpStatusCode[] fetches = [await FetchProblemAsync(pending), await FetchProblemAsync(pending), await FetchProblemAsync(pending)];

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.NotFound], fetches);
        ArrangementSummary run = await RunAsync(pending);
        Assert.Equal("failed", run.Status);
        Assert.StartsWith("Interrupted twice", run.Error);
    }

    [Fact]
    public async Task A_run_failed_as_interrupted_twice_stays_failed_when_a_late_proposal_arrives()
    {
        Guid failed = await SeedRunAsync(ArrangementRunStatus.Pending, computes: 2);
        await StartAsync();
        var proposal = new ArrangementProposalDocument(new Dictionary<string, GridRectangleDocument>(), 1, 2, ArrangementQuality.Optimal, TimeSpan.FromSeconds(1));
        using var content = new StringContent(proposal.ToJson(), Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await _client.PutAsync(
            new Uri($"/internal/world/arrangements/{failed}/proposal", UriKind.Relative), content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        ArrangementSummary run = await RunAsync(failed);
        Assert.Equal("failed", run.Status);
        Assert.StartsWith("Interrupted twice", run.Error);
    }

    [Fact]
    public async Task A_problem_fetch_for_a_run_that_is_no_longer_pending_is_answered_as_gone()
    {
        await WithFactoriesAsync();
        Guid ready = await SeedRunAsync(ArrangementRunStatus.Ready);

        Assert.Equal(HttpStatusCode.NotFound, await FetchProblemAsync(ready));
    }

    [Fact]
    public async Task The_problem_of_a_pending_run_is_not_made_from_an_outdated_analysis()
    {
        await WithFactoriesAsync();
        string content = await api.ContentOfAsync(_snapshot.Id, ResultKind.Analysis);
        Guid outdated = await api.CopyWithResultsAsync(_snapshot.Id, id => new StoredResult
        {
            SnapshotId = id, Kind = ResultKind.Analysis, Status = AnalysisStatus.Ready, Version = AnalysisDocument.CurrentVersion - 1, Content = content,
        });
        Guid pending = await SeedRunAsync(ArrangementRunStatus.Pending, snapshot: outdated);

        Assert.Equal(HttpStatusCode.Conflict, await FetchProblemAsync(pending));
    }
}
