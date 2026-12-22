using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Vehicles;

internal static class VehicleEndpoints
{
    public const string VehiclesFailedCode = "World.VehiclesFailed";

    public static RouteGroupBuilder MapVehicleEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/vehicles", GetAsync)
            .WithName("GetVehicles")
            .WithSummary("What the analysis works out of a snapshot's vehicles: their routes, round trips and where they refuel")
            .WithDescription("Every vehicle that drives by itself with its type, name, the game's saved error in its wording, its fuel, "
                + "its stops (the path node and the truck station docking there), its route leg by leg (the vehicle paths in order and the virtual length, "
                + "or why the leg has none: no way, or an exact tie), its route's virtual length, its round trip in seconds and the truck stations where it refuels. "
                + "Worked out in the background after the import and stored (ADR-0037): 202 with status pending until the vehicles are ready, a problem with the reason when they failed. "
                + "A snapshot imported before vehicle paths were read doesn't hold them, and answers so with no vehicles. Lengths are in metres.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);
        return world;
    }

    private static async Task<Results<Ok<VehiclesResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken)
    {
        StoredOfSnapshot stored = await outbox.StoredOfSnapshotAsync(id, ResultKind.Vehicles, cancellationToken);
        return stored switch
        {
            { Found: false } => TypedResults.NotFound(),
            { Content: { } content } => TypedResults.Ok(VehiclesResponse.From(VehiclePathsResult.FromJson(content))),
            { Error: { } error } => TypedResults.Problem(
                title: "The vehicles of this snapshot couldn't be worked out",
                detail: error,
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: new Dictionary<string, object?> { ["code"] = VehiclesFailedCode }),
            _ => TypedResults.Accepted($"/api/v1/world/snapshots/{id}/vehicles", new AnalysisPendingResponse(AnalysisStatus.Pending)),
        };
    }
}
