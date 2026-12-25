using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Drones;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Pipes;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.Vehicles;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.StoredResults;

internal static class InternalResultEndpoints
{
    public static RouteGroupBuilder MapInternalResultEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/flow-network", (Guid id, WorldDbContext db, CancellationToken cancellationToken) =>
            GetDocumentAsync(id, ResultKind.Analysis, snapshot => FlowNetworkDocument.From(snapshot.ToFlowNetwork()).ToJson(), db, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/analysis", (Guid id, WorkedOut<AnalysisDocument> analysis, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreAsync(id, ResultKind.Analysis, analysis.Result.Version, analysis.Result.ToJson(), analysis.Duration, handler, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/analysis/failure", (Guid id, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreFailureAsync(id, ResultKind.Analysis, failure, handler, cancellationToken));

        world.MapGet("/snapshots/{id:guid}/rails-document", (Guid id, WorldDbContext db, CancellationToken cancellationToken) =>
            GetDocumentAsync(id, ResultKind.Rails, snapshot => Wire.RailsDocument.From(snapshot).ToJson(), db, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/rails", (Guid id, WorkedOut<Wire.RailsResult> rails, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreAsync(id, ResultKind.Rails, rails.Result.Version, rails.Result.ToJson(), rails.Duration, handler, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/rails/failure", (Guid id, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreFailureAsync(id, ResultKind.Rails, failure, handler, cancellationToken));

        world.MapGet("/snapshots/{id:guid}/pipe-layout-document", (Guid id, WorldDbContext db, CancellationToken cancellationToken) =>
            GetDocumentAsync(id, ResultKind.Pipes, snapshot => PipeLayoutDocument.From(snapshot).ToJson(), db, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/pipes", (Guid id, WorkedOut<PipeResult> pipes, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreAsync(id, ResultKind.Pipes, pipes.Result.Version, pipes.Result.ToJson(), pipes.Duration, handler, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/pipes/failure", (Guid id, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreFailureAsync(id, ResultKind.Pipes, failure, handler, cancellationToken));

        world.MapGet("/snapshots/{id:guid}/vehicle-paths-document", (Guid id, WorldDbContext db, CancellationToken cancellationToken) =>
            GetDocumentAsync(id, ResultKind.Vehicles, snapshot => VehiclePathsDocument.From(snapshot).ToJson(), db, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/vehicles", (Guid id, WorkedOut<VehiclePathsResult> vehicles, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreAsync(id, ResultKind.Vehicles, vehicles.Result.Version, vehicles.Result.ToJson(), vehicles.Duration, handler, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/vehicles/failure", (Guid id, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreFailureAsync(id, ResultKind.Vehicles, failure, handler, cancellationToken));

        world.MapGet("/snapshots/{id:guid}/drones-document", (Guid id, WorldDbContext db, CancellationToken cancellationToken) =>
            GetDocumentAsync(id, ResultKind.Drones, snapshot => DronesDocument.From(snapshot).ToJson(), db, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/drones", (Guid id, WorkedOut<DronesResult> drones, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreAsync(id, ResultKind.Drones, drones.Result.Version, drones.Result.ToJson(), drones.Duration, handler, cancellationToken));
        world.MapPut("/snapshots/{id:guid}/drones/failure", (Guid id, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
            StoreFailureAsync(id, ResultKind.Drones, failure, handler, cancellationToken));
        return world;
    }

    private static async Task<Results<ContentHttpResult, NoContent, NotFound>> GetDocumentAsync(
        Guid id, ResultKind kind, Func<SnapshotDocument, string> documentOf, WorldDbContext db, CancellationToken cancellationToken)
    {
        if (await db.IsCurrentAsync(id, kind, cancellationToken))
        {
            return TypedResults.NoContent();
        }

        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        return snapshot is null
            ? TypedResults.NotFound()
            : TypedResults.Text(documentOf(snapshot.Value.Document), "application/json");
    }

    private static async Task<Results<NoContent, NotFound>> StoreAsync(
        Guid id, ResultKind kind, int version, string content, TimeSpan duration, StoreResultHandler handler, CancellationToken cancellationToken) =>
        await handler.StoreAsync(id, kind, version, content, duration, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static async Task<Results<NoContent, NotFound>> StoreFailureAsync(
        Guid id, ResultKind kind, AnalysisFailureRequest failure, StoreResultHandler handler, CancellationToken cancellationToken) =>
        await handler.StoreFailureAsync(id, kind, failure.Error ?? "The analysis service gave no reason", cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
