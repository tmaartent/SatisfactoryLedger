using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Arrangement;
using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Drones;
using SatisfactoryLedger.World.Factories;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;
using SatisfactoryLedger.World.Tracing;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.World;

public static class WorldModule
{
    public static IHostApplicationBuilder AddWorldModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDbContext<WorldDbContext>(options =>
            WorldDbContext.Configure(options, builder.Configuration.GetConnectionString(WorldDbContext.ConnectionStringName)));

        builder.EnrichNpgsqlDbContext<WorldDbContext>(settings => settings.DisableRetry = true);

        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddScoped<ImportSaveHandler>();
        builder.Services.AddScoped<DefineFactoryHandler>();

        builder.Services.AddScoped<StoreResultHandler>();
        builder.Services.AddHostedService<AnalysisRequeue>();
        builder.Services.AddHostedService<ArrangementRequeue>();

        return builder;
    }

    public static Wolverine.WolverineOptions AddWorldMessaging(this Wolverine.WolverineOptions options) =>
        AnalysisMessages.AddWorldMessaging(options);

    public static IEndpointRouteBuilder MapWorldEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/v1/world")
            .WithTags("World")
            .MapSnapshotEndpoints()
            .MapFactoryEndpoints()
            .MapAnalysisEndpoints()
            .MapTraceEndpoints()
            .MapWorldMapEndpoints()
            .MapFoundationEndpoints()
            .MapDesignRiskEndpoints()
            .MapRailEndpoints()
            .MapVehicleEndpoints()
            .MapDroneEndpoints()
            .MapArrangementEndpoints();

        endpoints.MapGroup("/internal/world")
            .ExcludeFromDescription()
            .MapInternalResultEndpoints()
            .MapInternalArrangementEndpoints();

        return endpoints;
    }

    public static async Task MigrateWorldDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
