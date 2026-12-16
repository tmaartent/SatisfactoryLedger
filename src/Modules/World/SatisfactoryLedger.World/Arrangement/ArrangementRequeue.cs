using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Persistence;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed partial class ArrangementRequeue(
    IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, TimeProvider clock, ILogger<ArrangementRequeue> logger)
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
            var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox<WorldDbContext>>();
            List<Guid> runs = await ToRequeueAsync(outbox.DbContext, clock.GetUtcNow(), stoppingToken);
            foreach (Guid id in runs)
            {
                await outbox.PublishAsync(new ArrangementRequested(id));
            }

            await outbox.SaveChangesAndFlushMessagesAsync(stoppingToken);
            if (runs.Count > 0)
            {
                LogRequeued(logger, runs.Count);
            }
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            LogRequeueFailed(logger, exception);
        }
    }

    public static async Task<List<Guid>> ToRequeueAsync(WorldDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        List<StoredArrangement> pending = await db.Arrangements
            .Where(run => run.Status == ArrangementRunStatus.Pending)
            .OrderBy(run => run.RequestedAt)
            .ToListAsync(cancellationToken);
        List<Guid> asked = [];
        foreach (StoredArrangement run in pending)
        {
            if (run.ComputedTwice)
            {
                run.FailAsInterruptedTwice(now);
            }
            else
            {
                asked.Add(run.Id);
            }
        }

        return asked;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Asked again for {Count} arrangement runs a restart left pending")]
    private static partial void LogRequeued(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Couldn't ask again for the pending arrangement runs; they'll be asked for at the next start")]
    private static partial void LogRequeueFailed(ILogger logger, Exception exception);
}
