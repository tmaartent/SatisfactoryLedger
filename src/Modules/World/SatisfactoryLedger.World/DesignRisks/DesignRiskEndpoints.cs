using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.StoredResults;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.DesignRisks;

internal static class DesignRiskEndpoints
{
    public const string PipesFailedCode = "World.PipesFailed";

    public static RouteGroupBuilder MapDesignRiskEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/design-risks", GetAsync)
            .WithName("GetDesignRisks")
            .WithSummary("What the Pipeline Manual advises against in a snapshot's pipe networks, whether or not it fails now")
            .WithDescription("Design risks, not findings: each kind with a title, a summary of the manual's advice and its pages. "
                + "Positions are in metres. A risk on a network with no machine or extractor on it is unconnected. "
                + "Worked out in the background after the import with the head lifts and stored (ADR-0037): "
                + "202 with status pending until they're ready, a problem with the reason when they failed.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static async Task<Results<Ok<DesignRisksResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken) =>
        await outbox.StoredOfSnapshotAsync(id, ResultKind.Pipes, cancellationToken) switch
        {
            { Found: false } => TypedResults.NotFound(),
            { Content: { } content } => TypedResults.Ok(DesignRisksResponse.From(PipeResult.FromJson(content))),
            { Error: { } error } => TypedResults.Problem(
                title: "The pipes of this snapshot couldn't be worked out",
                detail: error,
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: new Dictionary<string, object?> { ["code"] = PipesFailedCode }),
            _ => TypedResults.Accepted(
                $"/api/v1/world/snapshots/{id}/design-risks", new AnalysisPendingResponse(AnalysisStatus.Pending)),
        };
}
