using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Domain.Arrangement;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Arrangement;

internal static class InternalArrangementEndpoints
{
    public static RouteGroupBuilder MapInternalArrangementEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/arrangements/{id:guid}/problem", GetProblemAsync);
        world.MapPut("/arrangements/{id:guid}/proposal", StoreProposalAsync);
        world.MapPut("/arrangements/{id:guid}/failure", StoreFailureAsync);
        return world;
    }

    private static async Task<Results<ContentHttpResult, NotFound, Conflict>> GetProblemAsync(
        Guid id, WorldDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        StoredArrangement? run = await PendingAsync(db, id, cancellationToken);
        if (run is { ComputedTwice: true })
        {
            run.FailAsInterruptedTwice(clock.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
            return TypedResults.NotFound();
        }

        var snapshot = run is null ? null : await db.LoadSnapshotAsync(run.SnapshotId, cancellationToken);
        if (run is null || snapshot is null)
        {
            return TypedResults.NotFound();
        }

        Analysis.StoredAnalysis? stored = await db.Analyses.AsNoTracking().SingleOrDefaultAsync(analysis => analysis.SnapshotId == run.SnapshotId, cancellationToken);
        if (stored is not { Status: Analysis.AnalysisStatus.Ready, Content: { } content })
        {
            return TypedResults.Conflict();
        }

        MadeArrangement made = await ArrangementProblems.MakeAsync(db, run, snapshot.Value.Document, content, cancellationToken);
        string json = made.ToDocument(run.Seconds, run.Settings.Floor).ToJson();
        run.Problem = json;
        run.GridOriginX = made.Grid.OriginX;
        run.GridOriginY = made.Grid.OriginY;
        run.Computes++;
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Text(json, "application/json");
    }

    private static async Task<Results<NoContent, NotFound>> StoreProposalAsync(
        Guid id, ArrangementProposalDocument proposal, WorldDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        StoredArrangement? run = await PendingAsync(db, id, cancellationToken);
        if (run is null)
        {
            return TypedResults.NotFound();
        }

        run.Proposal = proposal.ToJson();
        run.Duration = proposal.Duration;
        run.ComputedAt = clock.GetUtcNow();
        run.Status = ArrangementRunStatus.Ready;
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> StoreFailureAsync(
        Guid id, ArrangementFailureRequest failure, WorldDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        StoredArrangement? run = await PendingAsync(db, id, cancellationToken);
        if (run is null)
        {
            return TypedResults.NotFound();
        }

        run.Error = failure.Error ?? "The analysis service gave no reason";
        run.ComputedAt = clock.GetUtcNow();
        run.Status = ArrangementRunStatus.Failed;
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static Task<StoredArrangement?> PendingAsync(WorldDbContext db, Guid id, CancellationToken cancellationToken) =>
        db.Arrangements.SingleOrDefaultAsync(arrangement => arrangement.Id == id && arrangement.Status == ArrangementRunStatus.Pending, cancellationToken);
}
