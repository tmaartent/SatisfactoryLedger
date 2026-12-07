using SatisfactoryLedger.Assistant.Models;

namespace SatisfactoryLedger.Assistant;

internal static class Program
{
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        builder.AddLedgerAssistant();
        builder.AddChatModels();
        WebApplication app = builder.Build();
        app.MapLedgerAssistant();
        await app.RunAsync();
    }
}
