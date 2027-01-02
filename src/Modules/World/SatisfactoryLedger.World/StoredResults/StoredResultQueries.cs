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

        IQueryable<StoredResult> holding = db.ThatHold(kind);
        var found = await db.Results
            .Where(result => result.SnapshotId == snapshotId && result.Kind == kind)
            .Select(result => new { Stored = result, Holds = holding.Any(held => held.SnapshotId == result.SnapshotId) })
            .SingleOrDefaultAsync(cancellationToken);
        switch (found)
        {
            case { Holds: true, Stored: { Status: AnalysisStatus.Ready, Content: { } content } }:
                return StoredOfSnapshot.Ready(content);
            case { Holds: true, Stored: { Status: AnalysisStatus.Failed, Error: { } error } }:
                return StoredOfSnapshot.Failed(error);
            case null or { Holds: false, Stored.Status: not AnalysisStatus.Pending }:
                await WorkOutAgainAsync(outbox, snapshotId, kind, found?.Stored, cancellationToken);
                break;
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
        db.Current(kind).AnyAsync(result => result.SnapshotId == snapshotId, cancellationToken);

    public static Task<string?> CurrentContentAsync(this WorldDbContext db, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken) =>
        db.Current(kind).AsNoTracking()
            .Where(result => result.SnapshotId == snapshotId)
            .Select(result => result.Content)
            .SingleOrDefaultAsync(cancellationToken);

    public static IQueryable<StoredResult> ThatHold(this WorldDbContext db, ResultKind kind)
    {
        int version = kind.CurrentVersion();
        return db.Results.Where(result => result.Kind == kind && result.Version == version && result.Status != AnalysisStatus.Pending);
    }

    public static IQueryable<StoredSnapshot> WithoutCurrent(this WorldDbContext db, ResultKind kind)
    {
        IQueryable<StoredResult> current = db.Current(kind);
        return db.Snapshots.Where(snapshot => !current.Any(result => result.SnapshotId == snapshot.Id));
    }

    private static IQueryable<StoredResult> Current(this WorldDbContext db, ResultKind kind) =>
        db.ThatHold(kind).Where(result => result.Status == AnalysisStatus.Ready);
}
