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
        TimeSpan makingAndStoring = times.CurrentValue.MakingAndStoringTime;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(makingAndStoring);
        var watch = Stopwatch.StartNew();
        ArrangementProblemDocument? problem = null;
        string? reason;
        try
        {
            problem = await world.GetArrangementProblemAsync(message.ArrangementId, deadline.Token);
            if (problem is null)
            {
                return;
            }

            TimeSpan left = TimeSpan.FromSeconds(problem.Seconds) + makingAndStoring - watch.Elapsed;
            deadline.CancelAfter(left > TimeSpan.Zero ? left : TimeSpan.Zero);
            reason = await SolveAndStoreAsync(message.ArrangementId, problem, world, deadline.Token);
        }
        catch (OperationCanceledException e) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            reason = TookTooLong(problem?.Seconds, makingAndStoring);
            LogFailed(logger, e, message.ArrangementId);
        }
        catch (HttpRequestException e) when (e.StatusCode is { } status)
        {
            reason = problem is null ? ProblemNotMade(status) : $"World answered {(int)status} {status} when the arrangement was stored.";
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

    private static async Task<string?> SolveAndStoreAsync(
        Guid arrangementId, ArrangementProblemDocument problem, WorldClient world, CancellationToken cancellationToken)
    {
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

    private static string TookTooLong(int? seconds, TimeSpan makingAndStoring)
    {
        string margin = makingAndStoring.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture);
        return seconds is { } solverTime
            ? $"The run took longer than its solver time of {solverTime} s plus {margin} s for making the problem and storing the result."
            : $"Making the problem took longer than {margin} s.";
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The arrangement {ArrangementId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid arrangementId);
}
