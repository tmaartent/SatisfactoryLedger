using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

using Wolverine;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal static class RailEndpoints
{
    public const string RailsFailedCode = "World.RailsFailed";

    public static RouteGroupBuilder MapRailEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/rails", GetAsync)
            .WithName("GetRails")
            .WithSummary("A snapshot's rail layout, as the world map draws it")
            .WithDescription("Every track with its curve, its length, the rail network and the block it belongs to and whether that is a path block, "
                + "every signal with its kind, where it stands and the way it faces, every train station with its name and its platforms in their row, "
                + "every buffer stop with the way the track end it closes runs out, every switch, and every train with its vehicles, its timetable stops, "
                + "its route predicted leg by leg (the tracks and blocks in order), the legs it has no route for, with why, and its risks with their count, "
                + "and every train risk kind with its title, summary, source and order, and whether it was checked. "
                + "Worked out in the background after the import and stored (ADR-0037): 202 with status pending until the rails are ready, a problem with the reason when they failed. "
                + "A snapshot read before trains were read answers every train risk kind not checked, with why. "
                + "Positions and tangents are in metres. A snapshot imported before rails were read doesn't hold the rails, and answers so with no tracks and nothing on them.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        world.MapGet("/snapshots/{id:guid}/rail-design-risks", GetDesignRisksAsync)
            .WithName("GetRailDesignRisks")
            .WithSummary("What will fail or is needless in a snapshot's rail networks, found from the layout alone")
            .WithDescription("Rail design risks, not findings: each kind with a title, a one-line summary, its source (the game's error or the wiki page) "
                + "and its order (stops trains, can lock or collide, minor), listed in that order, with how many there are. "
                + "Each risk says where it sits (a track end, a signal, a block or a stretch), the tracks to highlight, its numbers, its place in metres "
                + "and whether its rail network is unused. Worked out in the background after the import with the rails and stored (ADR-0037): "
                + "202 with status pending until they're ready, a problem with the reason when they failed. "
                + "A snapshot imported before rails were read answers every kind not checked, with why.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static async Task<Results<Ok<RailsResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, WorldDbContext db, [FromServices] IMessageBus bus, CancellationToken cancellationToken) =>
        await StoredAsync(id, db, bus, cancellationToken) switch
        {
            { Found: false } => TypedResults.NotFound(),
            { Rails: { } rails } => TypedResults.Ok(RailsResponse.From(rails)),
            { Error: { } error } => Failed(error),
            _ => Pending(id, "rails"),
        };

    private static async Task<Results<Ok<RailDesignRisksResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetDesignRisksAsync(
        Guid id, WorldDbContext db, [FromServices] IMessageBus bus, CancellationToken cancellationToken) =>
        await StoredAsync(id, db, bus, cancellationToken) switch
        {
            { Found: false } => TypedResults.NotFound(),
            { Rails: { } rails } => TypedResults.Ok(RailDesignRisksResponse.From(rails)),
            { Error: { } error } => Failed(error),
            _ => Pending(id, "rail-design-risks"),
        };

    private static async Task<(bool Found, Wire.RailsResult? Rails, string? Error)> StoredAsync(
        Guid id, WorldDbContext db, IMessageBus bus, CancellationToken cancellationToken)
    {
        if (!await db.Snapshots.AnyAsync(snapshot => snapshot.Id == id, cancellationToken))
        {
            return (false, null, null);
        }

        (string? content, string? error) = await db.StoredAsync(id, ResultKind.Rails, bus, cancellationToken);
        return (true, content is null ? null : Wire.RailsResult.FromJson(content), error);
    }

    private static Accepted<AnalysisPendingResponse> Pending(Guid id, string answer) =>
        TypedResults.Accepted($"/api/v1/world/snapshots/{id}/{answer}", new AnalysisPendingResponse(AnalysisStatus.Pending));

    private static ProblemHttpResult Failed(string error) => TypedResults.Problem(
        title: "The rails of this snapshot couldn't be worked out",
        detail: error,
        statusCode: StatusCodes.Status500InternalServerError,
        extensions: new Dictionary<string, object?> { ["code"] = RailsFailedCode });
}
