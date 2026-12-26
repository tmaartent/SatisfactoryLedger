using System.Text.Json;
using System.Text.Json.Serialization;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;

using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.DesignRisks;
using SatisfactoryLedger.Mcp.LedgerApi;
using SatisfactoryLedger.Mcp.Tools;

namespace SatisfactoryLedger.Mcp;

public static class LedgerMcp
{
    private const string ApiServiceName = "api";

    private const string Instructions =
        "Investigates a Satisfactory world the player imported: why machines run below full speed, where belts are full, what supply goes " +
        "unused. Start with get_findings_summary, then follow up with find_machines, list_findings or get_factory_findings; trace_upstream and trace_downstream find where a shortage or blockage starts. " +
        "Design risks, what will fail by design, are apart from the findings: get_design_risks_summary, then list_design_risks. find_trains, find_vehicles and find_drone_ports look one up by name, with its route or pairing and its risks. Rates are per " +
        "minute, shares and utilisation in percent, positions in metres. Use the in-game names (\"Iron Plate\"); get_recipes and " +
        "get_transport_tiers give the game's numbers, so check against them rather than recalling them. The tools only read.";

    private static readonly JsonSerializerOptions AnswerJson = new(McpJsonUtilities.DefaultOptions)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static IHostApplicationBuilder AddLedgerMcp(this IHostApplicationBuilder builder, Action<IHttpClientBuilder>? configureLedger = null)
    {
        builder.AddServiceDefaults();

        IHttpClientBuilder ledger = builder.Services.AddHttpClient<LedgerClient>(client =>
            client.BaseAddress = new Uri($"https+http://{ApiServiceName}"));
        configureLedger?.Invoke(ledger);

        builder.Services.AddMemoryCache();
        builder.Services.AddScoped<SnapshotChoice>();
        builder.Services.AddScoped<GameDataSource>();
        builder.Services.AddScoped<IDesignRiskFamily, PipeRisks>();
        builder.Services.AddScoped<IDesignRiskFamily>(services => new LayoutRisks("rail", services.GetRequiredService<LedgerClient>().GetRailDesignRisksAsync));
        builder.Services.AddScoped<IDesignRiskFamily, TrainRisks>();
        builder.Services.AddScoped<IDesignRiskFamily>(services => new LayoutRisks("vehiclePath", services.GetRequiredService<LedgerClient>().GetVehiclePathDesignRisksAsync));
        builder.Services.AddScoped<IDesignRiskFamily, VehicleRisks>();
        builder.Services.AddScoped<IDesignRiskFamily, DroneRisks>();
        builder.Services.AddScoped<DesignRiskFamilies>();

        builder.Services.AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation { Name = "satisfactory-ledger", Version = "1.0" };
                options.ServerInstructions = Instructions;
            })
            .WithHttpTransport()
            .WithTools<SnapshotTools>(AnswerJson)
            .WithTools<FactoryTools>(AnswerJson)
            .WithTools<MachineTools>(AnswerJson)
            .WithTools<TraceTools>(AnswerJson)
            .WithTools<CatalogTools>(AnswerJson)
            .WithTools<DesignRiskTools>(AnswerJson)
            .WithTools<LookupTools>(AnswerJson);

        return builder;
    }

    public static WebApplication MapLedgerMcp(this WebApplication app)
    {
        app.MapDefaultEndpoints();
        app.MapMcp("/mcp");
        return app;
    }
}
