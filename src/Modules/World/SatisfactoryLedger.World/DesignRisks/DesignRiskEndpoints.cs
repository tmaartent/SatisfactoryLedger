using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Pipes;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.DesignRisks;

internal static class DesignRiskEndpoints
{
    public static RouteGroupBuilder MapDesignRiskEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/design-risks", GetAsync)
            .WithName("GetDesignRisks")
            .WithSummary("What the Pipeline Manual advises against in a snapshot's pipe networks, whether or not it fails now")
            .WithDescription("Design risks, not findings: each kind with a title, a summary of the manual's advice and its pages. "
                + "Positions are in metres. A risk on a network with no machine or extractor on it is unconnected.");

        return world;
    }

    private static async Task<Results<Ok<DesignRisksResponse>, NotFound>> GetAsync(Guid id, WorldDbContext db, CancellationToken cancellationToken)
    {
        var snapshot = await db.LoadSnapshotAsync(id, cancellationToken);
        return snapshot is null ? TypedResults.NotFound() : TypedResults.Ok(DesignRisksResponse.From(PipeResult.Compute(PipeLayoutDocument.From(snapshot.Value.Document))));
    }
}
