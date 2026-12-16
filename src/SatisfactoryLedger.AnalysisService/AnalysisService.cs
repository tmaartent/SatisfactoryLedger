using Polly;

using SatisfactoryLedger.World.Contracts.Analysis;

using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

namespace SatisfactoryLedger.AnalysisService;

public static class AnalysisService
{
    private const string HttpsThenHttp = "https+http";

    private static readonly TimeSpan WorldCallAttemptTimeout = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan[] EveryFiveMinutesForAnHour = Enumerable.Repeat(TimeSpan.FromMinutes(5), 12).ToArray();

    public static IHostApplicationBuilder AddAnalysisService(this IHostApplicationBuilder builder, Action<IHttpClientBuilder>? configureWorldClientForTests = null)
    {
        builder.AddServiceDefaults();
        IConfigurationSection arrangement = builder.Configuration.GetSection(ArrangementTimes.Section);
        builder.Services.Configure<ArrangementTimes>(arrangement);
        ArrangementTimes times = arrangement.Get<ArrangementTimes>() ?? new ArrangementTimes();

        IHttpClientBuilder world = builder.Services.AddHttpClient<WorldClient>(client =>
        {
            client.BaseAddress = new Uri($"{HttpsThenHttp}://{AnalysisMessaging.ApiServiceName}");
            client.Timeout = TimeSpan.FromMinutes(5);
        });

#pragma warning disable EXTEXP0001
        world.RemoveAllResilienceHandlers().AddStandardResilienceHandler(options =>
#pragma warning restore EXTEXP0001
        {
            options.AttemptTimeout.Timeout = WorldCallAttemptTimeout;
            options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(5);
            options.CircuitBreaker.SamplingDuration = WorldCallAttemptTimeout * 2;
        });
        configureWorldClientForTests?.Invoke(world);

        builder.UseWolverine(options =>
        {
            options.ServiceName = "analysis";
            options.DefaultExecutionTimeout = times.BackstopAboveEveryRunsDeadline;
            options.OnException(
                    exception => exception is HttpRequestException or ExecutionRejectedException,
                    "World can't be reached")
                .RetryWithCooldown(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2))
                .Then.ScheduleRetry(EveryFiveMinutesForAnHour);
            options.UseRabbitMqUsingNamedConnection(AnalysisMessaging.RabbitMqConnectionName).AutoProvision();
            options.ListenToRabbitQueue(AnalysisMessaging.SnapshotsToAnalyseQueue).ProcessInline();
            options.ListenToRabbitQueue(AnalysisMessaging.ArrangementsToComputeQueue).ProcessInline();
            options.Discovery.IncludeAssembly(typeof(AnalysisService).Assembly);
            options.CodeGeneration.AlwaysUseServiceLocationFor<WorldClient>();
        });

        return builder;
    }
}
