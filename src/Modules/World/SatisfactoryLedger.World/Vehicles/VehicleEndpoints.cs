using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.StoredResults;

using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Vehicles;

internal static class VehicleEndpoints
{
    public const string VehiclesFailedCode = "World.VehiclesFailed";

    public static RouteGroupBuilder MapVehicleEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/vehicles", GetAsync)
            .WithName("GetVehicles")
            .WithSummary("What the analysis works out of a snapshot's vehicles: their routes, round trips, where they refuel and their vehicle risks")
            .WithDescription("Every vehicle that drives by itself with its type and the type's name, its own name, the game's saved error in its wording, its fuel, "
                + "its stops (the path node and the truck station docking there, with its name and whether it is for fluids), its route leg by leg (the vehicle paths in order and the virtual length, "
                + "or why the leg has none, no way or an exact tie, as a code with its text beside it), its route's virtual length, its round trip in seconds and the truck stations where it refuels. "
                + "The vehicle risks (BR-A30) are one list, in the order of their kinds: not enough stations, a station it can't reach (with the stop it comes from), "
                + "no fuel on the route (none of its stops can refuel it), "
                + "a truck station of the other form, solid or fluid, a wait cycle at intersections (with each stop where a vehicle stands in an intersection and the vehicles that wait there), "
                + "a fuel stop that can't keep up (its fuel and each vehicle's share, and as its numbers what its vehicles need a minute and what its belts could bring), "
                + "and a truck station on a through path (with the vehicles docking there and those held up). "
                + "A vehicle points into it with riskIndexes; a risk of several vehicles is listed once and pointed at by each of them. "
                + "Each kind comes once, in the order of the risks, with a title, a one-line summary, its source, its order, how many there are, "
                + "and why it wasn't checked, or not fully: a snapshot without the paths' blocks or the fuel at a stop, a legacy path on a route, "
                + "a truck station whose fuel need isn't known, or a flow analysis that is still being worked out or failed: only the fuel stops wait for it. "
                + "While flowAnalysisPending is true the flow analysis is still being worked out: ask again for the fuel stops, which join the list then, so an index can point at another risk in the next answer. "
                + "Worked out in the background after the import and stored (ADR-0037): 202 with status pending until the vehicles are ready, a problem with the reason when they failed. "
                + "A snapshot imported before vehicle paths were read doesn't hold them, and answers so with no vehicles and why its vehicle risks were not checked. Lengths are in metres.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        world.MapGet("/snapshots/{id:guid}/vehicle-path-design-risks", GetDesignRisksAsync)
            .WithName("GetVehiclePathDesignRisks")
            .WithSummary("What is wrong with a snapshot's vehicle paths, found from the layout alone")
            .WithDescription("Vehicle path design risks, not findings: each kind with a title, a one-line summary, its source (the Truck Test World item that showed it) "
                + "and its order, listed in that order, with how many there are: a truck station off the vehicle paths, and a dead end. "
                + "Each risk says where it sits (the truck station or the path node), the vehicle paths to highlight, its numbers, its place in metres, "
                + "the truck station's name or whether paths only arrive or only leave, and whether its vehicle path network is unused. "
                + "A station off the paths is never marked unused: that no vehicle can use it is the risk. "
                + "Worked out in the background after the import with the vehicles and stored (ADR-0037): "
                + "202 with status pending until they're ready, a problem with the reason when they failed. "
                + "A snapshot imported before vehicle paths were read answers why its vehicle path design risks were not checked.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static async Task<Results<Ok<VehiclesResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken)
    {
        StoredOfSnapshot flow = await outbox.StoredOfSnapshotAsync(id, ResultKind.Analysis, cancellationToken);
        if (!flow.Found)
        {
            return TypedResults.NotFound();
        }

        AnalysisDocument? analysis = flow.Content is { } content ? AnalysisDocument.FromJson(content) : null;
        return await outbox.AnswerAsync(
            id,
            OfTheVehicles("vehicles", vehicles => VehiclesResponse.From(vehicles.WithTheFlow(analysis, flow.Error))),
            cancellationToken);
    }

    private static Task<Results<Ok<VehiclePathDesignRisksResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetDesignRisksAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken) =>
        outbox.AnswerAsync(id, OfTheVehicles("vehicle-path-design-risks", VehiclePathDesignRisksResponse.From), cancellationToken);

    private static StoredAnswer<T> OfTheVehicles<T>(string path, Func<VehiclePathsResult, T> from)
        where T : class =>
        new(ResultKind.Vehicles, path, "The vehicles of this snapshot couldn't be worked out", VehiclesFailedCode, content => from(VehiclePathsResult.FromJson(content)));
}
