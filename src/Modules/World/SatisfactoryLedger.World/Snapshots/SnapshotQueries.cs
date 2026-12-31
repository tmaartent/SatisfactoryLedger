using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Persistence;

namespace SatisfactoryLedger.World.Snapshots;

internal static class SnapshotQueries
{
    public static async Task<(string World, SnapshotDocument Document)?> LoadSnapshotAsync(
        this WorldDbContext db, Guid id, CancellationToken cancellationToken)
    {
        var found = await db.Snapshots.AsNoTracking()
            .Where(snapshot => snapshot.Id == id)
            .Select(snapshot => new { snapshot.SessionName, snapshot.Content })
            .SingleOrDefaultAsync(cancellationToken);

        return found is null ? null : (found.SessionName, SnapshotDocument.FromJson(found.Content));
    }

    public static async Task<FoundationsDocument?> LoadFoundationsAsync(this WorldDbContext db, Guid id, CancellationToken cancellationToken)
    {
        string? foundations = await db.Snapshots.AsNoTracking()
            .Where(snapshot => snapshot.Id == id)
            .Select(snapshot => snapshot.Foundations)
            .SingleOrDefaultAsync(cancellationToken);

        return foundations is null ? null : FoundationsDocument.FromJson(foundations);
    }

    public static async Task<SnapshotDocument?> LoadLatestOfWorldAsync(this WorldDbContext db, string world, CancellationToken cancellationToken)
    {
        string? content = await db.Snapshots.AsNoTracking()
            .Where(snapshot => snapshot.SessionName == world)
            .OrderByDescending(snapshot => snapshot.ImportedAt)
            .Select(snapshot => snapshot.Content)
            .FirstOrDefaultAsync(cancellationToken);

        return content is null ? null : SnapshotDocument.FromJson(content);
    }
}
