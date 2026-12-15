using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Persistence;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.StoredResults;

internal static class StoredResultQueries
{
    public static async Task<(bool Found, string? Content, string? Error)> StoredOfSnapshotAsync(
        this IDbContextOutbox<WorldDbContext> outbox, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken)
    {
        WorldDbContext db = outbox.DbContext;
        if (!await db.Snapshots.AnyAsync(snapshot => snapshot.Id == snapshotId, cancellationToken))
        {
            return (false, null, null);
        }

        StoredResult? stored = await db.Results
            .SingleOrDefaultAsync(result => result.SnapshotId == snapshotId && result.Kind == kind, cancellationToken);
        if (stored is { IsCurrent: true, Content: { } content })
        {
            return (true, content, null);
        }

        if (stored is { Status: AnalysisStatus.Failed, Error: { } error } && (stored.Version == 0 || stored.Version == kind.CurrentVersion()))
        {
            return (true, null, error);
        }

        if (stored is null || (stored.Status != AnalysisStatus.Pending && stored.Version != kind.CurrentVersion()))
        {
            await WorkOutAgainAsync(outbox, snapshotId, kind, stored, cancellationToken);
        }

        return (true, null, null);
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

    public static async Task<bool> IsCurrentAsync(this WorldDbContext db, Guid snapshotId, ResultKind kind, CancellationToken cancellationToken)
    {
        int version = kind.CurrentVersion();
        return await db.Results.AnyAsync(
            result => result.SnapshotId == snapshotId && result.Kind == kind && result.Status == AnalysisStatus.Ready && result.Version == version,
            cancellationToken);
    }

    public static IQueryable<StoredSnapshot> WithoutCurrent(this WorldDbContext db, ResultKind kind)
    {
        int version = kind.CurrentVersion();
        return db.Snapshots.Where(snapshot => !db.Results.Any(result =>
            result.SnapshotId == snapshot.Id && result.Kind == kind && result.Status == AnalysisStatus.Ready && result.Version == version));
    }
}
