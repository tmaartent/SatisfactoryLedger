namespace SatisfactoryLedger.Mcp.Tests;

internal static partial class IronWorld
{
    public const string PipeRisksPath = $"/api/v1/world/snapshots/{Newest}/design-risks";

    private static readonly object[] CoalPlant =
    [
        PipeMachine("coal-1", "Build_GeneratorCoal_C"),
        PipeMachine("water-1", "Build_WaterPump_C"),
        PipeMachine("coal-2", "Build_GeneratorCoal_C"),
    ];

    public static FakeLedgerApi WithAPipeRiskOn(string piece)
    {
        FakeLedgerApi api = Api();
        api.Answer(PipeRisksPath, PipeRisksWith(PipeRisk("nearTheLimit", piece, CoalPlant)));
        return api;
    }

    private static void Pipes(FakeLedgerApi api) => api.Answer(PipeRisksPath, PipeRisksWith(
        PipeRisk("pumpThatLiftsNothing", PieceOf("Build_PipelinePump_C", 11), CoalPlant, Number("room left without it", 4.2, "m")),
        PipeRisk("pumpWithoutPower", PieceOf("Build_PipelinePump_C", 12), CoalPlant, Number("pipes only unpowered pumps lift", 6, null)),
        PipeRisk("bufferTooHighToFill", PieceOf("Build_PipeStorageTank_C", 13), [], Number("top above the reach", 2.5, "m"))));

    private static string PieceOf(string className, int number) => $"Persistent_Level:PersistentLevel.{className}_{number}";

    private static object PipeRisksWith(params object[] risks) => new
    {
        risks,
        kinds = new[]
        {
            PipeKind("pumpWithoutPower", "A pump without power"),
            PipeKind("valveBuiltBackwards", "A valve built backwards", notCheckedBecause: "The snapshot doesn't say which way its valves point."),
            PipeKind("nearTheLimit", "Near the limit"),
            PipeKind("bufferTooHighToFill", "A buffer too high to fill"),
            PipeKind("pumpThatLiftsNothing", "A pump that lifts nothing"),
        },
    };

    private static object PipeRisk(string kind, string piece, object[] machines, params object[] numbers) => new
    {
        kind,
        piece,
        position = new { x = 12.5, y = -30, z = 4 },
        machines,
        unconnected = machines.Length == 0,
        numbers,
        placement = (string?)null,
    };

    private static object PipeMachine(string id, string className) => new { id, className, recipe = (string?)null };

    private static object PipeKind(string kind, string title, string? notCheckedBecause = null) => new
    {
        kind,
        title,
        summary = title + ".",
        pages = "p. 5",
        count = 1,
        @checked = notCheckedBecause is null,
        notCheckedBecause,
    };
}
