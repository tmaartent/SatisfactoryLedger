using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Persistence;

namespace SatisfactoryLedger.World.StoredResults;

internal sealed class StoreResultHandler(WorldDbContext db, TimeProvider clock)
{
    public async Task<bool> StoreAsync(Guid snapshotId, ResultKind kind, int version, string content, TimeSpan duration, CancellationToken cancellationToken) =>
        await StoreAsync(snapshotId, kind, stored =>
        {
            stored.Status = AnalysisStatus.Ready;
            stored.Version = version;
            stored.Content = content;
            stored.Duration = duration;
            stored.Error = null;
        }, cancellationToken);

    public async Task<bool> StoreFailureAsync(Guid snapshotId, ResultKind kind, string error, CancellationToken cancellationToken) =>
        await StoreAsync(snapshotId, kind, stored =>
        {
            stored.Status = AnalysisStatus.Failed;
            stored.Version = kind.CurrentVersion();
            stored.Error = error;
        }, cancellationToken);

    private async Task<bool> StoreAsync(Guid snapshotId, ResultKind kind, Action<StoredResult> update, CancellationToken cancellationToken)
    {
        if (!await db.Snapshots.AnyAsync(snapshot => snapshot.Id == snapshotId, cancellationToken))
        {
            return false;
        }

        StoredResult? stored = await db.Results.FindAsync([snapshotId, kind], cancellationToken);
        if (stored is null)
        {
            stored = StoredResult.PendingFor(snapshotId, kind);
            db.Results.Add(stored);
        }

        update(stored);
        stored.ComputedAt = clock.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
