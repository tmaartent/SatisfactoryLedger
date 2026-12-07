namespace SatisfactoryLedger.Mcp;

internal static class Program
{
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        builder.AddLedgerMcp();
        WebApplication app = builder.Build();
        app.MapLedgerMcp();
        await app.RunAsync();
    }
}
