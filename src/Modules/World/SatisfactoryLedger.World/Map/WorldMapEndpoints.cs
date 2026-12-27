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
            .WithSummary("What the world map draws of a snapshot: its machines and providers, where they stand, its rail layout, its vehicle paths, its truck stations and its vehicles")
            .WithDescription("Positions are in the game's units (centimetres), except the rail layout's and the vehicle paths', which are in metres. How each machine runs comes from the snapshot's analysis. "
                + "The rail layout is every track with its curve, length, rail network and whether that network is unused (no train stops on it), every signal with its kind, place and the way it faces, "
                + "every buffer stop with the way its track end runs out, and every train station with its ends and its platforms; spare pieces are left out, and a snapshot imported before rails were read has none. "
                + "The tracks' blocks come from the rails, worked out in the background. "
                + "The vehicle paths are every path piece with its curve, vehicle path type, vehicle path network, whether that network is unused (no vehicle has a stop on it), "
                + "whether it is legacy, whether it is part of an intersection, and the game's verdict and virtual length per vehicle type, with the type's name. "
                + "The truck stations are every truck station with its name, place, whether it loads or unloads, whether it is a fluid truck station, its vehicle path network (a station whose docking node joins no path is a network of its own), "
                + "whether vehicles refuel there with the fuel handed out per minute and which fuel when it is the only one, and the vehicles that stop there with their type and its name. "
                + "The vehicle paths and truck stations are worked out from the snapshot on request, and a snapshot imported before vehicle paths were read has neither. "
                + "A drone port without belts is among the consumers, as a building; a snapshot imported before drones were read leaves it out. "
                + "The vehicles are every vehicle that drives by itself, at its saved place: where it stood when the game was saved, with the way it faced as a yaw in degrees, clockwise from east. "
                + "A snapshot imported before saved places were read has no vehicles here, and says that it doesn't hold saved places. "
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
