using System.Diagnostics;
using System.Globalization;
using System.Net;

using Microsoft.Extensions.Options;

using Polly;

using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Simulation;

namespace SatisfactoryLedger.AnalysisService;

public static partial class ArrangementRequestedHandler
{
    public static async Task HandleAsync(
        ArrangementRequested message,
        WorldClient world,
        IOptionsMonitor<ArrangementTimes> times,
        ILogger<ArrangementRequestedHandlerLog> logger,
        CancellationToken cancellationToken)
    {
        TimeSpan cap = times.CurrentValue.Cap;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(cap);
        var watch = Stopwatch.StartNew();
        int? seconds = null;
        string? reason;
        try
        {
            reason = await ComputeAsync(message.ArrangementId, world, problem =>
            {
                seconds = problem.Seconds;
                TimeSpan left = TimeSpan.FromSeconds(problem.Seconds) + cap - watch.Elapsed;
                deadline.CancelAfter(left > TimeSpan.Zero ? left : TimeSpan.Zero);
            }, deadline.Token);
        }
        catch (OperationCanceledException e) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            reason = TookTooLong(seconds, cap);
            LogFailed(logger, e, message.ArrangementId);
        }
        catch (HttpRequestException e) when (e.StatusCode is { } status)
        {
            reason = seconds is null ? ProblemNotMade(status) : $"World answered {(int)status} {status} when the arrangement was stored.";
            LogFailed(logger, e, message.ArrangementId);
        }
        catch (Exception e) when (e is not (OperationCanceledException or OutOfMemoryException or HttpRequestException or ExecutionRejectedException))
        {
            reason = e.Message;
            LogFailed(logger, e, message.ArrangementId);
        }

        if (reason is not null)
        {
            await world.PutArrangementFailureAsync(message.ArrangementId, reason, cancellationToken);
        }
    }

    private static async Task<string?> ComputeAsync(
        Guid arrangementId, WorldClient world, Action<ArrangementProblemDocument> fetched, CancellationToken cancellationToken)
    {
        ArrangementProblemDocument? problem = await world.GetArrangementProblemAsync(arrangementId, cancellationToken);
        if (problem is null)
        {
            return null;
        }

        fetched(problem);
        ArrangementProposalDocument proposal = ArrangementDocuments.Solve(problem, cancellationToken);
        if (proposal.Quality == ArrangementQuality.NotFound)
        {
            return proposal.NotFoundReason ?? "No layout was found.";
        }

        await world.PutArrangementAsync(arrangementId, proposal, cancellationToken);
        return null;
    }

    private static string ProblemNotMade(HttpStatusCode status) => status == HttpStatusCode.Conflict
        ? "The problem couldn't be made: the snapshot's analysis isn't ready."
        : $"The problem couldn't be made: World answered {(int)status} {status}.";

    private static string TookTooLong(int? seconds, TimeSpan cap)
    {
        string margin = cap.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture);
        return seconds is { } solverTime
            ? $"The run took longer than its solver time of {solverTime} s plus {margin} s for making the problem and storing the result."
            : $"Making the problem took longer than {margin} s.";
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The arrangement {ArrangementId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid arrangementId);
}
