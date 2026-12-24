using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Persistence;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.StoredResults;

internal static class StoredAnswers
{
    public static async Task<Results<Ok<T>, Accepted<AnalysisPendingResponse>, NotFound, ProblemHttpResult>> AnswerAsync<T>(
        this IDbContextOutbox<WorldDbContext> outbox, Guid snapshotId, StoredAnswer<T> answer, CancellationToken cancellationToken)
        where T : class =>
        await outbox.StoredOfSnapshotAsync(snapshotId, answer.Kind, cancellationToken) switch
        {
            { Found: false } => TypedResults.NotFound(),
            { Content: { } content } => answer.From(content) is { } found ? TypedResults.Ok(found) : TypedResults.NotFound(),
            { Error: { } error } => TypedResults.Problem(
                title: answer.FailedTitle,
                detail: error,
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: new Dictionary<string, object?> { ["code"] = answer.FailedCode }),
            _ => TypedResults.Accepted($"/api/v1/world/snapshots/{snapshotId}/{answer.Path}", new AnalysisPendingResponse(AnalysisStatus.Pending)),
        };
}
