using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using SatisfactoryLedger.Catalog.Browsing;
using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.Catalog.Imports;
using SatisfactoryLedger.Catalog.Persistence;
using SatisfactoryLedger.Catalog.Queries;

namespace SatisfactoryLedger.Catalog;

public static class CatalogModule
{
    public static IHostApplicationBuilder AddCatalogModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDbContext<CatalogDbContext>(options =>
            CatalogDbContext.Configure(options, builder.Configuration.GetConnectionString(CatalogDbContext.ConnectionStringName)));

        builder.EnrichNpgsqlDbContext<CatalogDbContext>();

        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddScoped<ImportCatalogHandler>();
        builder.Services.AddScoped<ImportResourceNodesHandler>();
        builder.Services.AddScoped<ImportMapArtHandler>();
        builder.Services.AddScoped<ImportIconsHandler>();

        builder.Services.AddScoped<ICatalogQueries, CatalogQueries>();

        return builder;
    }

    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/v1/catalog")
            .WithTags("Catalog")
            .MapImportEndpoints()
            .MapBrowseEndpoints()
            .MapMapArtEndpoints()
            .MapIconEndpoints();

        return endpoints;
    }

    public static async Task MigrateCatalogDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.MigrateAsync(cancellationToken);
    }
}