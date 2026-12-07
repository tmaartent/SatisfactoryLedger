using SatisfactoryLedger.World.Simulation;
using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.AnalysisService;

public static partial class SnapshotImportedHandler
{
    public static async Task HandleAsync(SnapshotImported message, WorldClient world, ILogger<SnapshotImportedHandlerLog> logger, CancellationToken cancellationToken)
    {
        FlowNetworkDocument? network = await world.GetFlowNetworkAsync(message.SnapshotId, cancellationToken);
        if (network is null)
        {
            return;
        }

        AnalysisDocument analysis;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            analysis = AnalysisDocument.Compute(network.ToNetwork());
        }
        catch (Exception e) when (e is not (OperationCanceledException or OutOfMemoryException))
        {
            LogFailed(logger, e, message.SnapshotId);
            await world.PutFailureAsync(message.SnapshotId, e.Message, cancellationToken);
            return;
        }

        await world.PutAnalysisAsync(message.SnapshotId, new AnalysisResult(watch.Elapsed, analysis), cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The analysis of snapshot {SnapshotId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid snapshotId);
}