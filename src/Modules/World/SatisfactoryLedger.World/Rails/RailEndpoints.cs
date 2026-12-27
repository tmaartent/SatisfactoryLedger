using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

using Wolverine.EntityFrameworkCore;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal static class RailEndpoints
{
    public const string RailsFailedCode = "World.RailsFailed";

    public static RouteGroupBuilder MapRailEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/rails", GetAsync)
            .WithName("GetRails")
            .WithSummary("What the analysis works out of a snapshot's rails: the blocks, the trains and their risks")
            .WithDescription("Every track's block by its id, the block's colour and whether it is a path block (the tracks' curves, signals, buffer stops and stations are on the map), "
                + "every switch, and every train with its cars, its timetable stops, "
                + "its route predicted leg by leg (the tracks and blocks in order, with a problem when signals keep the train from the station and the route ignores them), and the legs it has no route for, with why; a leg's problem comes as a code with its text beside it. "
                + "The train risks (BR-A27) are one list, in the order of their kinds. "
                + "A train points into it with riskIndexes; a risk of several trains is listed once and pointed at by each of them. "
                + "Every train risk kind comes with its title, summary, source, order and how many there are. "
                + "Worked out in the background after the import and stored with the kind texts (ADR-0037): 202 with status pending until the rails are ready, a problem with the reason when they failed. "
                + "A snapshot read before trains were read answers why its train risks were not checked. "
                + "Positions are in metres. A snapshot imported before rails were read doesn't hold the rails, and answers so with no tracks and nothing on them.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        world.MapGet("/snapshots/{id:guid}/rail-design-risks", GetDesignRisksAsync)
            .WithName("GetRailDesignRisks")
            .WithSummary("What will fail or is needless in a snapshot's rail networks, found from the layout alone")
            .WithDescription("Rail design risks, not findings: each kind with a title, a one-line summary, its source (the game's error or the wiki page) "
                + "and its order (stops trains, can lock or collide, minor), listed in that order, with how many there are. "
                + "Each risk says where it sits (a track end, a signal, a block or a stretch), the tracks to highlight, its numbers, its place in metres "
                + "and whether its rail network is unused. Worked out in the background after the import with the rails and stored (ADR-0037): "
                + "202 with status pending until they're ready, a problem with the reason when they failed. "
                + "A snapshot imported before rails were read answers why its rail design risks were not checked.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static Task<Results<Ok<RailsResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken) =>
        outbox.AnswerAsync(id, OfTheRails("rails", RailsResponse.From), cancellationToken);

    private static Task<Results<Ok<RailDesignRisksResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetDesignRisksAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken) =>
        outbox.AnswerAsync(id, OfTheRails("rail-design-risks", RailDesignRisksResponse.From), cancellationToken);

    private static StoredAnswer<T> OfTheRails<T>(string path, Func<Wire.RailsResult, T> from)
        where T : class =>
        new(ResultKind.Rails, path, "The rails of this snapshot couldn't be worked out", RailsFailedCode, content => from(Wire.RailsResult.FromJson(content)));
}
