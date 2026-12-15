using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Simulation;

namespace SatisfactoryLedger.AnalysisService;

public static partial class ArrangementRequestedHandler
{
    public static async Task HandleAsync(
        ArrangementRequested message, WorldClient world, ILogger<ArrangementRequestedHandlerLog> logger, CancellationToken cancellationToken)
    {
        ArrangementProblemDocument? problem = await world.GetArrangementProblemAsync(message.ArrangementId, cancellationToken);
        if (problem is null)
        {
            return;
        }

        ArrangementProposalDocument proposal;
        try
        {
            proposal = ArrangementDocuments.Solve(problem, cancellationToken);
        }
        catch (Exception e) when (e is not (OperationCanceledException or OutOfMemoryException))
        {
            LogFailed(logger, e, message.ArrangementId);
            await world.PutArrangementFailureAsync(message.ArrangementId, e.Message, cancellationToken);
            return;
        }

        await world.PutArrangementAsync(message.ArrangementId, proposal, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The arrangement {ArrangementId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid arrangementId);
}
