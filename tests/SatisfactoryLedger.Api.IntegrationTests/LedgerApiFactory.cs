using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using SatisfactoryLedger.AnalysisService;

using SatisfactoryLedger.Catalog.Persistence;
using SatisfactoryLedger.World.Persistence;

using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

[assembly: AssemblyFixture(typeof(SatisfactoryLedger.Api.IntegrationTests.LedgerApiFactory))]

namespace SatisfactoryLedger.Api.IntegrationTests;

public sealed class LedgerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RabbitMqContainer _rabbitmq = new RabbitMqBuilder("rabbitmq:4-alpine").Build();
    private IHost? _analysisService;

    public int UnreachableCalls { get; set; }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitmq.StartAsync());

        Uri api = Server.BaseAddress;
        HostApplicationBuilder service = Host.CreateApplicationBuilder();
        service.Configuration["ConnectionStrings:rabbitmq"] = _rabbitmq.GetConnectionString();
        service.AddAnalysisService(world => world
            .ConfigurePrimaryHttpMessageHandler(() => new Reachability(this) { InnerHandler = Server.CreateHandler() })
            .ConfigureHttpClient(client => client.BaseAddress = api));
        _analysisService = service.Build();
        await _analysisService.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:ledger", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:rabbitmq", _rabbitmq.GetConnectionString());
    }

    public async Task ResetAsync()
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await TruncateAsync(scope.ServiceProvider.GetRequiredService<CatalogDbContext>());
        await TruncateAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>());
    }

    private static async Task TruncateAsync(DbContext db)
    {
        string tables = string.Join(", ", db.Model.GetEntityTypes()
            .Select(entity => $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"")
            .Distinct());
        string truncate = "TRUNCATE " + tables;
        await db.Database.ExecuteSqlRawAsync(truncate);
    }

    public override async ValueTask DisposeAsync()
    {
        if (_analysisService is not null)
        {
            await _analysisService.StopAsync();
            _analysisService.Dispose();
        }

        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbitmq.DisposeAsync();
    }
}

file sealed class Reachability(LedgerApiFactory api) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (api.UnreachableCalls > 0)
        {
            api.UnreachableCalls--;
            throw new HttpRequestException($"{request.RequestUri} can't be reached (a test said so).");
        }

        return base.SendAsync(request, cancellationToken);
    }
}
