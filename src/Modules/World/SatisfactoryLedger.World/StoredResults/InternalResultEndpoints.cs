using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.StoredResults;

internal static class InternalResultEndpoints
{
    public static RouteGroupBuilder MapInternalResultEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/rails-document", GetRailsDocumentAsync);
        world.MapPut("/snapshots/{id:guid}/rails", StoreRailsAsync);
        world.MapPut("/snapshots/{id:guid}/rails/failure", (Guid id, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreFailureAsync(id, ResultKind.Rails, failure, handler, cancellationToken));
        return world;
    }

    private static async Task<Results<ContentHttpResult, NoContent, NotFound>> GetRailsDocumentAsync(Guid id, WorldDbContext db, CancellationToken cancellationToken)
    {
        if (await db.IsCurrentAsync(id, ResultKind.Rails, cancellationToken))
        {
            return TypedResults.NoContent();
        }

        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        return snapshot is null
            ? TypedResults.NotFound()
            : TypedResults.Text(Wire.RailsDocument.From(snapshot.Value.Document).ToJson(), "application/json");
    }

    private static async Task<Results<NoContent, NotFound>> StoreRailsAsync(
        Guid id, WorkedOut<Wire.RailsResult> rails, StoreResultHandler handler, CancellationToken cancellationToken) =>
        await handler.StoreAsync(id, ResultKind.Rails, rails.Result.Version, rails.Result.ToJson(), rails.Duration, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static async Task<Results<NoContent, NotFound>> StoreFailureAsync(
        Guid id, ResultKind kind, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
        await handler.StoreFailureAsync(id, kind, failure.Error ?? "The analysis service gave no reason", cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
