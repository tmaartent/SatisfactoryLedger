using System.Text.Json;
using System.Text.Json.Serialization;

using SatisfactoryLedger.Assistant.Explaining;
using SatisfactoryLedger.Assistant.LedgerTools;

namespace SatisfactoryLedger.Assistant;

public static class LedgerAssistant
{
    private const string McpServiceName = "mcp";

    public static IHostApplicationBuilder AddLedgerAssistant(this IHostApplicationBuilder builder, Action<IHttpClientBuilder>? configureTools = null)
    {
        builder.AddServiceDefaults();
        builder.Services.AddProblemDetails();
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

        IHttpClientBuilder tools = builder.Services.AddHttpClient<LedgerToolsClient>(client =>
            client.BaseAddress = new Uri($"http://{McpServiceName}"));
        configureTools?.Invoke(tools);

        builder.Services.AddScoped<FindingExplainer>();
        return builder;
    }

    public static WebApplication MapLedgerAssistant(this WebApplication app)
    {
        app.MapDefaultEndpoints();
        app.MapAssistantEndpoints();
        return app;
    }
}
