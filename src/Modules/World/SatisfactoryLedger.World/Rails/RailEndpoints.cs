using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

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
                + "its route predicted leg by leg (the tracks and blocks in order), the legs it has no route for, with why, and its risks with their count, "
                + "and every train risk kind with its title, summary, source and order, and whether it was checked, worked out on request from the stored snapshot. "
                + "A snapshot read before trains were read answers every train risk kind not checked, with why. "
                + "Positions and tangents are in metres. A snapshot imported before rails were read doesn't hold the rails, and answers so with no tracks and nothing on them.");

        world.MapGet("/snapshots/{id:guid}/rail-design-risks", GetDesignRisksAsync)
            .WithName("GetRailDesignRisks")
            .WithSummary("What will fail or is needless in a snapshot's rail networks, found from the layout alone")
            .WithDescription("Rail design risks, not findings: each kind with a title, a one-line summary, its source (the game's error or the wiki page) "
                + "and its order (stops trains, can lock or collide, minor), listed in that order, with how many there are. "
                + "Each risk says where it sits (a track end, a signal, a block or a stretch), the tracks to highlight, its numbers, its place in metres "
                + "and whether its rail network is unused. Worked out on request from the stored snapshot. "
                + "A snapshot imported before rails were read answers every kind not checked, with why.");

        return world;
    }

    private static async Task<Results<Ok<RailsResponse>, NotFound>> GetAsync(Guid id, WorldDbContext db, CancellationToken cancellationToken)
    {
        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        return snapshot is null ? TypedResults.NotFound() : TypedResults.Ok(RailsResponse.From(RailsOf(snapshot.Value.Document)));
    }

    private static async Task<Results<Ok<RailDesignRisksResponse>, NotFound>> GetDesignRisksAsync(Guid id, WorldDbContext db, CancellationToken cancellationToken)
    {
        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        return snapshot is null ? TypedResults.NotFound() : TypedResults.Ok(RailDesignRisksResponse.From(RailsOf(snapshot.Value.Document)));
    }

    private static Wire.RailsResult RailsOf(SnapshotDocument snapshot) => Wire.RailsResult.Compute(Wire.RailsDocument.From(snapshot));
}
