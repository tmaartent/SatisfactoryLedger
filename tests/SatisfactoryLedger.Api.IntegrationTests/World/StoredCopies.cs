using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

internal static class StoredCopies
{
    public static async Task<Guid> CopyWithResultsAsync(this LedgerApiFactory api, Guid original, params Func<Guid, StoredResult>[] resultsFor)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        StoredSnapshot source = await db.Snapshots.AsNoTracking().SingleAsync(snapshot => snapshot.Id == original, TestContext.Current.CancellationToken);
        List<StoredResult> results = await db.Results.AsNoTracking().Where(stored => stored.SnapshotId == original).ToListAsync(TestContext.Current.CancellationToken);
        var copy = new StoredSnapshot
        {
            Id = Guid.CreateVersion7(), SessionName = source.SessionName, GameBuild = source.GameBuild, SavedAt = source.SavedAt,
            ImportedAt = source.ImportedAt, Counts = source.Counts, UnknownRecipes = source.UnknownRecipes, Unsupported = source.Unsupported,
            Content = source.Content, Foundations = source.Foundations,
        };
        db.Snapshots.Add(copy);
        List<StoredResult> chosen = [.. resultsFor.Select(resultFor => resultFor(copy.Id))];
        db.Results.AddRange(chosen);
        db.Results.AddRange(results
            .Where(stored => chosen.TrueForAll(result => result.Kind != stored.Kind))
            .Select(stored => new StoredResult
            {
                SnapshotId = copy.Id, Kind = stored.Kind, Status = stored.Status, Version = stored.Version, Content = stored.Content,
                Duration = stored.Duration, Error = stored.Error,
            }));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return copy.Id;
    }
}
