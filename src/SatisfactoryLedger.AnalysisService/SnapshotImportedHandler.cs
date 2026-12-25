using System.Diagnostics;
using System.Net;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Simulation;

namespace SatisfactoryLedger.AnalysisService;

public static partial class SnapshotImportedHandler
{
    public static async Task HandleAsync(SnapshotImported message, WorldClient world, ILogger<SnapshotImportedHandlerLog> logger, CancellationToken cancellationToken)
    {
        Guid id = message.SnapshotId;
        await Task.WhenAll(
            WorkOutAsync(
                "analysis",
                id,
                () => world.GetFlowNetworkAsync(id, cancellationToken),
                network => AnalysisDocument.Compute(network.ToNetwork()),
                analysis => world.PutAnalysisAsync(id, analysis, cancellationToken),
                world,
                logger,
                cancellationToken),
            WorkOutAsync(
                "rails",
                id,
                () => world.GetRailsDocumentAsync(id, cancellationToken),
                RailsResult.Compute,
                rails => world.PutRailsAsync(id, rails, cancellationToken),
                world,
                logger,
                cancellationToken),
            WorkOutAsync(
                "pipes",
                id,
                () => world.GetPipeLayoutDocumentAsync(id, cancellationToken),
                PipeResult.Compute,
                pipes => world.PutPipesAsync(id, pipes, cancellationToken),
                world,
                logger,
                cancellationToken),
            WorkOutAsync(
                "vehicles",
                id,
                () => world.GetVehiclePathsDocumentAsync(id, cancellationToken),
                VehiclePathsResult.Compute,
                vehicles => world.PutVehiclesAsync(id, vehicles, cancellationToken),
                world,
                logger,
                cancellationToken),
            WorkOutAsync(
                "drones",
                id,
                () => world.GetDronesDocumentAsync(id, cancellationToken),
                DronesResult.Compute,
                drones => world.PutDronesAsync(id, drones, cancellationToken),
                world,
                logger,
                cancellationToken));
    }

    private static async Task WorkOutAsync<TDocument, TResult>(
        string kind,
        Guid snapshotId,
        Func<Task<TDocument?>> fetch,
        Func<TDocument, TResult> compute,
        Func<WorkedOut<TResult>, Task> store,
        WorldClient world,
        ILogger logger,
        CancellationToken cancellationToken)
        where TDocument : class
    {
        TDocument? document;
        try
        {
            document = await fetch();
        }
        catch (Exception e) when (!IsPassing(e))
        {
            LogFailed(logger, e, kind, snapshotId);
            await world.PutFailureAsync(snapshotId, kind, $"Its document couldn't be fetched from World: {e.Message}", cancellationToken);
            return;
        }

        if (document is null)
        {
            return;
        }

        TResult result;
        var watch = Stopwatch.StartNew();
        try
        {
            result = await Task.Run(() => compute(document));
        }
        catch (Exception e) when (e is not (OperationCanceledException or OutOfMemoryException))
        {
            LogFailed(logger, e, kind, snapshotId);
            await world.PutFailureAsync(snapshotId, kind, e.Message, cancellationToken);
            return;
        }

        await store(new WorkedOut<TResult>(watch.Elapsed, result));
    }

    private static bool IsPassing(Exception e) => e is OperationCanceledException or OutOfMemoryException
        or HttpRequestException { StatusCode: null or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout };

    [LoggerMessage(Level = LogLevel.Error, Message = "The {Kind} of snapshot {SnapshotId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, string kind, Guid snapshotId);
}
