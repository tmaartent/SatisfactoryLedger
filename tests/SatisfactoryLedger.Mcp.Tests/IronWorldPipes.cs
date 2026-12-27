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

    private static void Pipes(FakeLedgerApi api) => api.Answer(PipeRisksPath, PipeRisksWith(
        PipeRisk("pumpThatLiftsNothing", "piece-11", "Build_PipelinePump_C", CoalPlant, Number("room left without it", 4.2, "m")),
        PipeRisk("pumpWithoutPower", "piece-12", "Build_PipelinePump_C", CoalPlant, Number("pipes only unpowered pumps lift", 6, null)),
        PipeRisk("bufferTooHighToFill", "piece-13", "Build_PipeStorageTank_C", [], Number("top above the reach", 2.5, "m")),
        PipeRisk("bufferTooHighToFill", "piece-14", "Build_PipeStorageTank_C", [PipeMachine("platform-1", "Build_TrainDockingStationLiquid_C")], Number("top above the reach", 1.5, "m"))));

    private static object PipeRisksWith(params object[] risks) => new
    {
        risks,
        kinds = new[]
        {
            PipeKind("pumpWithoutPower", "stopsTheFlow", "A pump without power"),
            PipeKind("nearTheLimit", "canStopAMachineLater", "Near the limit"),
            PipeKind("valveBuiltBackwards", "worksBadly", "A valve built backwards", notCheckedBecause: "The snapshot doesn't say which way its valves point."),
            PipeKind("bufferTooHighToFill", "worksBadly", "A buffer too high to fill"),
            PipeKind("pumpThatLiftsNothing", "needless", "A pump that lifts nothing"),
        },
    };

    private static object PipeRisk(string kind, string piece, string pieceClassName, object[] machines, params object[] numbers) => new
    {
        kind,
        piece,
        pieceClassName,
        position = new { x = 12.5, y = -30, z = 4 },
        machines,
        unused = machines != CoalPlant,
        numbers,
        placement = (string?)null,
    };

    private static object PipeMachine(string id, string className) => new { id, className, recipe = (string?)null };

    private static object PipeKind(string kind, string order, string title, string? notCheckedBecause = null) => new
    {
        kind,
        title,
        summary = title + ".",
        source = "Pipeline Manual, p. 5",
        sourceUrl = "https://example.test/Pipeline_Manual.pdf",
        order,
        count = 1,
        notCheckedBecause,
    };
}
