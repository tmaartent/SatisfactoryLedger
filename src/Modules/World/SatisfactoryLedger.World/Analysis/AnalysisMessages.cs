using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Arrangement;

using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;

namespace SatisfactoryLedger.World.Analysis;

internal static class AnalysisMessages
{
    public const string OutboxSchema = "wolverine";

    public static WolverineOptions AddWorldMessaging(WolverineOptions options)
    {
        options.ServiceName = "ledger-api";
        options.PersistMessagesWithPostgresqlUsingNamedConnection(WorldDbContext.ConnectionStringName, OutboxSchema);
        options.UseEntityFrameworkCoreTransactions();
        options.UseRabbitMqUsingNamedConnection(AnalysisMessaging.RabbitMqConnectionName).AutoProvision();
        options.PublishMessage<SnapshotImported>().ToRabbitQueue(AnalysisMessaging.SnapshotsToAnalyseQueue).UseDurableOutbox();
        options.PublishMessage<ArrangementRequested>().ToRabbitQueue(AnalysisMessaging.ArrangementsToComputeQueue).UseDurableOutbox();
        return options;
    }
}