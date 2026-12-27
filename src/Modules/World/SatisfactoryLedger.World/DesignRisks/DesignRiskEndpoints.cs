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

    private static readonly StoredAnswer<DesignRisksResponse> DesignRisks = new(
        ResultKind.Pipes, "design-risks", "The pipes of this snapshot couldn't be worked out", PipesFailedCode, content => DesignRisksResponse.From(PipeResult.FromJson(content)));

    public static RouteGroupBuilder MapDesignRiskEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/design-risks", GetAsync)
            .WithName("GetDesignRisks")
            .WithSummary("What the Pipeline Manual advises against in a snapshot's pipe networks, whether or not it fails now")
            .WithDescription("Design risks, not findings: each kind with a title, a summary of the manual's advice, its pages in the manual "
                + "and its order (stops the flow, can stop a machine later, works badly, needless), listed in that order, with how many there are. "
                + "A kind the snapshot lacks a fact for says why it wasn't checked. "
                + "Positions are in metres. A risk on an unconnected network, one with no machine or extractor on it, is unused. "
                + "Worked out in the background after the import with the head lifts and stored (ADR-0037): "
                + "202 with status pending until they're ready, a problem with the reason when they failed.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return world;
    }

    private static Task<Results<Ok<DesignRisksResponse>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id, [FromServices] IDbContextOutbox<WorldDbContext> outbox, CancellationToken cancellationToken) =>
        outbox.AnswerAsync(id, DesignRisks, cancellationToken);
}
