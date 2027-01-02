using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Analysis;

internal static class AnalysisEndpoints
{
    public const string AnalysisFailedCode = "World.AnalysisFailed";
    public const string AnalysisFailedTitle = "The analysis of this snapshot failed";

    public static RouteGroupBuilder MapAnalysisEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/analysis", AnalyseAsync)
            .WithName("AnalyseSnapshot")
            .WithSummary("The findings of a snapshot: every machine, why it runs below 100%, bottlenecks, unused supply, and sources of unknown rate")
            .WithDescription("Computed in the background after the import and stored (ADR-0017): 202 with status pending until it's ready. Rates per minute, to 4 decimals. Every list starts with the worst. A finding in a part of the world that didn't settle is marked approximate.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        world.MapGet("/snapshots/{id:guid}/factories/{factoryId:guid}/analysis", AnalyseFactoryAsync)
            .WithName("AnalyseFactory")
            .WithSummary("The findings of one factory in a snapshot: what it makes, its machines and belts, and the suppliers that feed it (BR-A14)")
            .WithDescription("Made from the snapshot's stored analysis: 202 with status pending until that's ready. Not found when the snapshot or factory doesn't exist, the factory belongs to another world, or its output belt isn't in this snapshot (BR-W11).")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static async Task<Results<Ok<AnalysisResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> AnalyseAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken)
    {
        var snapshot = await outbox.DbContext.LoadSnapshotAsync(id, cancellationToken);
        if (snapshot is null)
        {
            return TypedResults.NotFound();
        }

        return await outbox.AnswerAsync(id, OfTheFlow(analysis => SnapshotAnalysis.For(snapshot.Value.Document, analysis)), cancellationToken);
    }

    private static async Task<Results<Ok<FactoryAnalysisResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> AnalyseFactoryAsync(
        Guid id, Guid factoryId, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken)
    {
        WorldDbContext db = outbox.DbContext;
        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        Factories.StoredFactory? factory = await db.Factories.FindAsync([factoryId], cancellationToken);
        if (snapshot is null || factory is null || factory.World != snapshot.Value.World)
        {
            return TypedResults.NotFound();
        }

        List<Factories.StoredFactory> factories = await db.Factories.AsNoTracking()
            .Where(other => other.World == factory.World)
            .OrderBy(other => other.Id)
            .ToListAsync(cancellationToken);
        return await outbox.AnswerAsync(
            id,
            OfTheFlow(analysis => SnapshotAnalysis.ForFactory(snapshot.Value.Document, factory, analysis, factories)),
            cancellationToken);
    }

    internal static StoredAnswer<T> OfTheFlow<T>(Func<AnalysisDocument, T?> from)
        where T : class =>
        new(ResultKind.Analysis, "analysis", AnalysisFailedTitle, AnalysisFailedCode, content => from(AnalysisDocument.FromJson(content)));
}
