using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.Catalog.Persistence;

namespace SatisfactoryLedger.Api.IntegrationTests.Catalog;

public sealed class CatalogMigrationTests(LedgerApiFactory api) : IAsyncLifetime
{
    private const string BeforeDesignHeadLift = "20261124183158_AddItemGas";

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_pump_stored_before_its_head_lift_was_named_the_design_head_lift_keeps_it()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        CatalogDbContext db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        IMigrator migrator = db.GetService<IMigrator>();

        try
        {
            await migrator.MigrateAsync(BeforeDesignHeadLift, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO catalog.pumps (id, name, head_lift_metres, is_in_game) VALUES ('Build_PipelinePumpMk2_C', 'Pipeline Pump Mk.2', 50, true)",
                cancellationToken);
        }
        finally
        {
            await migrator.MigrateAsync(targetMigration: null, cancellationToken);
        }

        ICatalogQueries catalog = scope.ServiceProvider.GetRequiredService<ICatalogQueries>();
        IReadOnlyList<CatalogPump> pumps = await catalog.GetPumpsAsync(["Build_PipelinePumpMk2_C"], cancellationToken);

        Assert.Equal([new CatalogPump("Build_PipelinePumpMk2_C", DesignHeadLiftMetres: 50m)], pumps);
    }
}
