using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Persistence;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.StoredResults;

internal static class StoredResultQueries
{
    public static async Task<StoredOfSnapshot> StoredOfSnapshotAsync(
        this IDbContextOutbox<WorldDbContext> outbox, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken)
    {
        WorldDbContext db = outbox.DbContext;
        if (!await db.Snapshots.AnyAsync(snapshot => snapshot.Id == snapshotId, cancellationToken))
        {
            return StoredOfSnapshot.NoSnapshot;
        }

        StoredResult? stored = await db.Results
            .SingleOrDefaultAsync(result => result.SnapshotId == snapshotId && result.Kind == kind, cancellationToken);
        if (stored is { IsCurrent: true, Content: { } content })
        {
            return StoredOfSnapshot.Ready(content);
        }

        if (stored is { Status: AnalysisStatus.Failed, Error: { } error } && (stored.Version == 0 || stored.Version == kind.CurrentVersion()))
        {
            return StoredOfSnapshot.Failed(error);
        }

        if (stored is null || (stored.Status != AnalysisStatus.Pending && stored.Version != kind.CurrentVersion()))
        {
            await WorkOutAgainAsync(outbox, snapshotId, kind, stored, cancellationToken);
        }

        return StoredOfSnapshot.Pending;
    }

    private static async Task WorkOutAgainAsync(
        IDbContextOutbox<WorldDbContext> outbox, Guid snapshotId, ResultKind kind, StoredResult? stored, CancellationToken cancellationToken)
    {
        if (stored is null)
        {
            outbox.DbContext.Results.Add(StoredResult.PendingFor(snapshotId, kind));
        }
        else
        {
            stored.Status = AnalysisStatus.Pending;
        }

        await outbox.PublishAsync(new SnapshotImported(snapshotId));
        try
        {
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            outbox.DbContext.ChangeTracker.Clear();
        }
    }

    public static Task<bool> IsCurrentAsync(this WorldDbContext db, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken) =>
        db.Results.Where(StoredResult.CurrentOf(kind)).AnyAsync(result => result.SnapshotId == snapshotId, cancellationToken);

    public static Task<string?> CurrentContentAsync(this WorldDbContext db, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken) =>
        db.Results.AsNoTracking().Where(StoredResult.CurrentOf(kind))
            .Where(result => result.SnapshotId == snapshotId)
            .Select(result => result.Content)
            .SingleOrDefaultAsync(cancellationToken);

    public static Task<string?> ReadyContentAsync(this WorldDbContext db, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken) =>
        db.Results.AsNoTracking()
            .Where(result => result.SnapshotId == snapshotId && result.Kind == kind && result.Status == AnalysisStatus.Ready)
            .Select(result => result.Content)
            .SingleOrDefaultAsync(cancellationToken);

    public static IQueryable<StoredResult> AtCurrentVersion(this WorldDbContext db, ResultKind kind)
    {
        int version = kind.CurrentVersion();
        return db.Results.Where(result => result.Kind == kind && result.Version == version);
    }

    public static IQueryable<StoredSnapshot> WithoutCurrent(this WorldDbContext db, ResultKind kind)
    {
        IQueryable<StoredResult> current = db.Results.Where(StoredResult.CurrentOf(kind));
        return db.Snapshots.Where(snapshot => !current.Any(result => result.SnapshotId == snapshot.Id));
    }
}
