namespace SatisfactoryLedger.AnalysisService;

internal static class Program
{
    public static async Task Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.AddAnalysisService();
        await builder.Build().RunAsync();
    }
}
