using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Arrangement;
using SatisfactoryLedger.World.Persistence;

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

    private async Task<Guid> SeedRunAsync(ArrangementRunStatus status, bool requeued = false)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        var run = new StoredArrangement
        {
            Id = Guid.CreateVersion7(),
            World = "Development",
            SnapshotId = _snapshot.Id,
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
            Requeued = requeued,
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
    public async Task A_pending_run_already_asked_for_again_fails_as_interrupted_twice_and_is_not_asked_for()
    {
        Guid requeued = await SeedRunAsync(ArrangementRunStatus.Pending, requeued: true);

        List<Guid> asked = await StartAsync();

        Assert.Empty(asked);
        ArrangementSummary run = await RunAsync(requeued);
        Assert.Equal("failed", run.Status);
        Assert.StartsWith("Interrupted twice", run.Error);
    }

    [Fact]
    public async Task A_run_pending_at_two_startups_in_a_row_is_asked_for_once_then_fails()
    {
        Guid pending = await SeedRunAsync(ArrangementRunStatus.Pending);

        List<Guid> first = await StartAsync();
        List<Guid> second = await StartAsync();

        Assert.Equal([pending], first);
        Assert.Empty(second);
        Assert.Equal("failed", (await RunAsync(pending)).Status);
    }
}
