namespace SatisfactoryLedger.World.Contracts.Analysis;

public static class AnalysisMessaging
{
    public const string SnapshotsToAnalyseQueue = "world.snapshots-to-analyse";

    public const string ArrangementsToComputeQueue = "world.arrangements-to-compute";

    public const string RabbitMqConnectionName = "rabbitmq";

    public const string ApiServiceName = "api";
}
