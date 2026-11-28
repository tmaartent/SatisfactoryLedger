using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using SatisfactoryLedger.Assistant.LedgerTools;
using SatisfactoryLedger.Mcp;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// The ledger's MCP server in memory, as the AppHost runs it, over one case's world (its API answered by a
/// <see cref="CaseLedger"/>), and the Assistant's own MCP client of it: the facts a player's explanation stands on.
/// </summary>
internal sealed class CaseTools : IAsyncDisposable
{
    private readonly WebApplication _mcp;
    private readonly HttpClient _http;

    private CaseTools(WebApplication mcp)
    {
        _mcp = mcp;
        _http = mcp.GetTestClient();
        Client = new LedgerToolsClient(_http, NullLoggerFactory.Instance);
    }

    public LedgerToolsClient Client { get; }

    public static async Task<CaseTools> StartAsync(CaseWorld world, CancellationToken cancellationToken)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.AddLedgerMcp(ledger => ledger
            .ConfigurePrimaryHttpMessageHandler(() => new CaseLedger(world))
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("http://api.case")));
        WebApplication mcp = builder.Build();
        mcp.MapLedgerMcp();
        await mcp.StartAsync(cancellationToken);
        return new CaseTools(mcp);
    }

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        await _mcp.DisposeAsync();
    }
}
