using Anthropic;
using Anthropic.Core;

using Microsoft.Extensions.AI;

namespace SatisfactoryLedger.Assistant.Models;

internal static class ChatModelSetup
{
    private const string LocalModelConnectionName = "chat";

    private const string DefaultClaudeModel = "claude-sonnet-5-5";

    public static IHostApplicationBuilder AddChatModels(this IHostApplicationBuilder builder)
    {
        bool showPrompts = builder.Environment.IsDevelopment();
        List<string> keys = [ChatModels.Local];

        builder.AddOllamaApiClient(LocalModelConnectionName)
            .AddKeyedChatClient(ChatModels.Local, telemetry => telemetry.EnableSensitiveData = showPrompts);

#pragma warning disable EXTEXP0001
        builder.Services.AddHttpClient($"{LocalModelConnectionName}_httpClient").RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

        if (builder.Configuration["Anthropic:ApiKey"] is { Length: > 0 } apiKey)
        {
            string model = builder.Configuration["Anthropic:Model"] ?? DefaultClaudeModel;
            builder.Services
                .AddKeyedChatClient(ChatModels.Claude, _ => new AnthropicClient(new ClientOptions { ApiKey = apiKey }).AsIChatClient(model))
                .UseOpenTelemetry(configure: telemetry => telemetry.EnableSensitiveData = showPrompts);
            keys.Add(ChatModels.Claude);
        }

        builder.Services.AddSingleton(new ChatModels(keys));
        return builder;
    }
}
