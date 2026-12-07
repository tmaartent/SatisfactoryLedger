using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Domain.Arrangement;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Arrangement;

internal static class ArrangementProblems
{
    public static async Task<MadeArrangement> MakeAsync(
        WorldDbContext db, StoredArrangement run, SnapshotDocument snapshot, string analysis, CancellationToken cancellationToken)
    {
        return WorldArrangement.Of(snapshot, AnalysisDocument.FromJson(analysis), await FactoriesAsync(db, run, cancellationToken), run.Settings);
    }

    public static async Task<ArrangementProblem> PlacingAsync(WorldDbContext db, StoredArrangement run, SnapshotDocument snapshot, CancellationToken cancellationToken) =>
        WorldArrangement.Placing(snapshot, await FactoriesAsync(db, run, cancellationToken), run.Settings);

    private static Task<List<Factories.StoredFactory>> FactoriesAsync(WorldDbContext db, StoredArrangement run, CancellationToken cancellationToken) =>
        db.Factories.AsNoTracking()
            .Where(factory => factory.World == run.World)
            .OrderBy(factory => factory.Id)
            .ToListAsync(cancellationToken);

    public static string NoRoom(ArrangementProblem problem, bool footprints)
    {
        int free = problem.FreeCells;
        if (footprints)
        {
            int needed = problem.Factories.Sum(factory => factory.Now.Width * factory.Now.Depth);
            return $"{problem.Factories.Count} factories cover {needed} foundations but {free} are free in the area: "
                + "make the area larger or keep less out.";
        }

        return $"{problem.Factories.Count} factories but {free} free {(free == 1 ? "plot" : "plots")} in the area: "
            + "make the plots or roads smaller, the area larger, or keep less out.";
    }
}
