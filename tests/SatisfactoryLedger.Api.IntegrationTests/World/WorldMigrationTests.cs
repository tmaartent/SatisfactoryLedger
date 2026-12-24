using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldMigrationTests(LedgerApiFactory api) : IAsyncLifetime
{
    private const string BeforeTheAnalysisWasAStoredResult = "20261215234434_ArrangementComputes";

    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_analyses_stored_in_their_own_table_become_stored_results_ready_or_failed_as_they_were()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot imported = await _client.ImportSaveAsync(WorldClient.TestWorld);
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        Guid failed = await api.CopyWithResultsAsync(imported.Id);
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        WorldDbContext db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        IMigrator migrator = db.GetService<IMigrator>();

        try
        {
            await migrator.MigrateAsync(BeforeTheAnalysisWasAStoredResult, cancellationToken);
            string content = $$"""{"version":{{AnalysisDocument.CurrentVersion}}}""";
            await db.Database.ExecuteSqlAsync(
                $"UPDATE world.snapshot_analyses SET status = 'Ready', content = {content}::jsonb, duration = '00:00:02' WHERE snapshot_id = {imported.Id}",
                cancellationToken);
            await db.Database.ExecuteSqlAsync(
                $"UPDATE world.snapshot_analyses SET status = 'Failed', content = NULL, duration = NULL, error = 'The service ran out of patience' WHERE snapshot_id = {failed}",
                cancellationToken);
        }
        finally
        {
            await migrator.MigrateAsync(targetMigration: null, cancellationToken);
        }

        List<StoredResult> analyses = await db.Results.AsNoTracking()
            .Where(result => result.Kind == ResultKind.Analysis)
            .OrderBy(result => result.SnapshotId)
            .ToListAsync(cancellationToken);
        Assert.Equal(
            [
                (imported.Id, AnalysisStatus.Ready, AnalysisDocument.CurrentVersion, $$"""{"version": {{AnalysisDocument.CurrentVersion}}}""", (TimeSpan?)TimeSpan.FromSeconds(2), (string?)null),
                (failed, AnalysisStatus.Failed, AnalysisDocument.CurrentVersion, null, null, "The service ran out of patience"),
            ],
            analyses.Select(result => (result.SnapshotId, result.Status, result.Version, result.Content, result.Duration, result.Error)));
    }
}
