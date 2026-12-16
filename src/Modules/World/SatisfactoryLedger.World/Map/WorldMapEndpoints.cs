using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Map;

internal static class WorldMapEndpoints
{
    public static RouteGroupBuilder MapWorldMapEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/map", GetAsync)
            .WithName("GetWorldMap")
            .WithSummary("What the world map draws of a snapshot: its machines and providers, where they stand")
            .WithDescription("Positions are in the game's units (centimetres). How each machine runs comes from the snapshot's analysis. "
                + "A pipe's head lift comes from the pipes worked out in the background after the import (ADR-0037): "
                + "the map answers without head lifts until they're ready, so ask for the design risks to know when they are.");

        return world;
    }

    private static async Task<Results<Ok<WorldMapResponse>, NotFound>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken)
    {
        StoredOfSnapshot pipes = await outbox.StoredOfSnapshotAsync(id, ResultKind.Pipes, cancellationToken);
        var snapshot = pipes.Found ? await outbox.DbContext.LoadSnapshotAsync(id, cancellationToken) : null;
        return snapshot is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(WorldMap.For(snapshot.Value.Document, pipes.Content is null ? null : PipeResult.FromJson(pipes.Content)));
    }
}
