using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.StoredResults;

using Wolverine;

namespace SatisfactoryLedger.World.Analysis;

internal sealed partial class AnalysisRequeue(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, ILogger<AnalysisRequeue> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!await StartedAsync(stoppingToken))
        {
            return;
        }

        try
        {
            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            List<Guid> snapshots = await ToAnalyseAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>(), stoppingToken);
            IMessageBus bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            foreach (Guid id in snapshots)
            {
                await bus.PublishAsync(new SnapshotImported(id));
            }

            if (snapshots.Count > 0)
            {
                LogRequeued(logger, snapshots.Count);
            }
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            LogRequeueFailed(logger, exception);
        }
    }

    private async Task<bool> StartedAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenRegistration onStarted = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        using CancellationTokenRegistration onStopping = stoppingToken.Register(() => started.TrySetCanceled(stoppingToken));
        try
        {
            await started.Task;
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public static async Task<List<Guid>> ToAnalyseAsync(WorldDbContext db, CancellationToken cancellationToken)
    {
        IQueryable<StoredSnapshot> toAnalyse = db.Snapshots
            .Where(snapshot => !db.Analyses.Any(analysis =>
                analysis.SnapshotId == snapshot.Id && analysis.Status == AnalysisStatus.Ready && analysis.Version == AnalysisDocument.CurrentVersion));
        foreach (ResultKind kind in ResultKinds.All)
        {
            toAnalyse = toAnalyse.Union(db.WithoutCurrent(kind));
        }

        return await toAnalyse.AsNoTracking()
            .OrderBy(snapshot => snapshot.ImportedAt)
            .Select(snapshot => snapshot.Id)
            .ToListAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Asked for the analysis of {Count} snapshots with an analysis or a result kind missing, failed or outdated")]
    private static partial void LogRequeued(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Couldn't ask for the analysis of the snapshots without a current one; they'll be asked for at the next start")]
    private static partial void LogRequeueFailed(ILogger logger, Exception exception);
}