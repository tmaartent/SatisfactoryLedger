using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Drones;

internal static class DroneEndpoints
{
    public const string DronesFailedCode = "World.DronesFailed";

    public static RouteGroupBuilder MapDroneEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/drones", GetAsync)
            .WithName("GetDrones")
            .WithSummary("What the analysis works out of a snapshot's drones: the two ports each one flies between and where it was queueing, every drone port, and the drone risks")
            .WithDescription("Every drone with its home port and the port that one is paired with, each with its name and place in metres, "
                + "ordered by the home port's name and then the paired port's, a port without a name last. "
                + "A drone whose home port has no pairing has no paired port. A drone that was queueing when the save was made says at which port and for how many seconds. "
                + "The ports are all drone ports of the snapshot, one without a drone too, by name. "
                + "A port points into the drones with basedIndexes (those whose home it is), flyingInIndexes (those whose home is paired with it) and queueingIndexes (those that were queueing there). "
                + "The drone risks (BR-A31) are one list, first what stops a drone, and within a kind by the name of the port each is about. "
                + "A drone points into it with riskIndexes; one port's risk is pointed at by every drone using that port. "
                + "A port points at the risks of its own that no flight of its own shows: its drone has no pairing, or its pairing no drone. "
                + "Worked out in the background after the import and stored (ADR-0037): 202 with status pending until the drones are ready, a problem with the reason when they failed. "
                + "A snapshot imported before drones were read doesn't hold them, and answers so with no drones and no ports, and says why its risks weren't checked.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static Task<Results<Ok<DronesResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken) =>
        outbox.AnswerAsync(
            id,
            new StoredAnswer<DronesResponse>(
                ResultKind.Drones,
                "drones",
                "The drones of this snapshot couldn't be worked out",
                DronesFailedCode,
                content => DronesResponse.From(DronesResult.FromJson(content))),
            cancellationToken);
}
