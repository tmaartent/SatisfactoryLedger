using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Persistence;

using Wolverine;

namespace SatisfactoryLedger.World.StoredResults;

internal static class StoredResultQueries
{
    public static async Task<(bool Found, string? Content, string? Error)> StoredOfSnapshotAsync(
        this WorldDbContext db, Guid snapshotId, ResultKind kind, IMessageBus bus, CancellationToken cancellationToken)
    {
        if (!await db.Snapshots.AnyAsync(snapshot => snapshot.Id == snapshotId, cancellationToken))
        {
            return (false, null, null);
        }

        (string? content, string? error) = await db.StoredAsync(snapshotId, kind, bus, cancellationToken);
        return (true, content, error);
    }

    public static async Task<(string? Content, string? Error)> StoredAsync(
        this WorldDbContext db, Guid snapshotId, ResultKind kind, IMessageBus bus, CancellationToken cancellationToken)
    {
        StoredResult? stored = await db.Results.AsNoTracking()
            .SingleOrDefaultAsync(result => result.SnapshotId == snapshotId && result.Kind == kind, cancellationToken);
        if (stored is { IsCurrent: true, Content: { } content })
        {
            return (content, null);
        }

        if (stored is { Status: AnalysisStatus.Failed, Error: { } error } && (stored.Version == 0 || stored.Version == kind.CurrentVersion()))
        {
            return (null, error);
        }

        if (stored is null || (stored.Status != AnalysisStatus.Pending && stored.Version != kind.CurrentVersion()))
        {
            await bus.PublishAsync(new SnapshotImported(snapshotId));
        }

        return (null, null);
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
