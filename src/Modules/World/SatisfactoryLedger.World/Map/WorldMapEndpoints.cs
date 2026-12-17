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
            .WithSummary("What the world map draws of a snapshot: its machines and providers, where they stand, and its rail layout")
            .WithDescription("Positions are in the game's units (centimetres), except the rail layout's, which are in metres. How each machine runs comes from the snapshot's analysis. "
                + "The rail layout is every track with its curve, length, rail network and whether that network is unused (no train stops on it), every signal with its kind, place and the way it faces, "
                + "every buffer stop with the way its track end runs out, and every train station with its ends and its platforms; spare pieces are left out, and a snapshot imported before rails were read has none. "
                + "The tracks' blocks come from the rails, worked out in the background. "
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
