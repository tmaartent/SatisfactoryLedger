using System.Net.Http.Json;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.World;
using SatisfactoryLedger.Catalog.Persistence;

namespace SatisfactoryLedger.Api.IntegrationTests.Catalog;

public sealed class CatalogMigrationTests(LedgerApiFactory api) : IAsyncLifetime
{
    private const string BeforeDesignHeadLift = "20261124183158_AddItemGas";

    private const string PipeAfterAPump = "Build_PipelineMK2_C_2147177182";

    private const double HeadLiftToSpareAtTheDesignWithTheGamesPumps = 7;

    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_pump_stored_before_its_head_lift_was_named_the_design_head_lift_keeps_it()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _client.ImportAsync(CatalogClient.GameFile);
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        CatalogDbContext db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        IMigrator migrator = db.GetService<IMigrator>();

        try
        {
            await migrator.MigrateAsync(BeforeDesignHeadLift, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """
                DELETE FROM catalog.pumps;
                INSERT INTO catalog.pumps (id, name, head_lift_metres, is_in_game) VALUES
                    ('Build_PipelinePump_C', 'Pipeline Pump Mk.1', 120, true),
                    ('Build_PipelinePumpMk2_C', 'Pipeline Pump Mk.2', 150, true)
                """,
                cancellationToken);
        }
        finally
        {
            await migrator.MigrateAsync(targetMigration: null, cancellationToken);
        }

        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);
        await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");
        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/map", cancellationToken))!;

        JsonNode pipe = map["conveyors"]!.AsArray()
            .Single(conveyor => conveyor!["id"]!.GetValue<string>() == WorldClient.Id(PipeAfterAPump))!;
        Assert.Equal("withinHeadLift", pipe["headLift"]!["status"]!.GetValue<string>());
        Assert.Equal(HeadLiftToSpareAtTheDesignWithTheGamesPumps + 100, pipe["headLift"]!["metres"]!.GetValue<double>(), 1);
    }
}
