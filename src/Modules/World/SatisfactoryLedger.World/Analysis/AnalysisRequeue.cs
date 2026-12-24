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
        if (!await lifetime.StartedAsync(stoppingToken))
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

    public static async Task<List<Guid>> ToAnalyseAsync(WorldDbContext db, CancellationToken cancellationToken)
    {
        IQueryable<StoredSnapshot> toAnalyse = ResultKinds.All
            .Select(db.WithoutCurrent)
            .Aggregate((some, others) => some.Union(others));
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