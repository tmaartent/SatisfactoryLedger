using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Rails;

internal static class RailEndpoints
{
    public static RouteGroupBuilder MapRailEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/rails", GetAsync)
            .WithName("GetRails")
            .WithSummary("A snapshot's rail layout, as the world map draws it")
            .WithDescription("Every track with its curve, its length, the rail network and the block it belongs to and whether that is a path block, "
                + "every signal with its kind, where it stands and the way it faces, every train station with its name and its platforms in their row, "
                + "every buffer stop with the way the track end it closes runs out, every switch, and every train with its vehicles, its timetable stops, "
                + "its route predicted leg by leg (the tracks and blocks in order) and the legs it has no route for, with why, worked out on request from the stored snapshot. "
                + "Positions and tangents are in metres. A snapshot imported before rails were read doesn't hold the rails, and answers so with no tracks and nothing on them.");

        return world;
    }

    private static async Task<Results<Ok<RailsResponse>, NotFound>> GetAsync(Guid id, WorldDbContext db, CancellationToken cancellationToken)
    {
        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        return snapshot is null ? TypedResults.NotFound() : TypedResults.Ok(SnapshotRails.For(snapshot.Value.Document));
    }
}
