namespace SatisfactoryLedger.Mcp.Tests;

internal static partial class IronWorld
{
    public const string RailDesignRisksPath = $"/api/v1/world/snapshots/{Newest}/rail-design-risks";

    private static void RailDesign(FakeLedgerApi api) => api.Answer(RailDesignRisksPath, new
    {
        risks = new[]
        {
            RailDesignRisk("ringOfBlocks", "block", CoalMineAt(1204.6), [Number("block(s)", 3, null), Number("train(s)", 2, null)], trains: ["Iron Express", "Coal Runner"]),
            RailDesignRisk("deadEnd", "trackEnd", CoalMineAt(340.4), []),
            RailDesignRisk("deadEndStation", "station", CoalMineAt(0), []),
            RailDesignRisk("deadEnd", "trackEnd", nearestStation: null, [], unused: true),
        },
        kinds = new[]
        {
            Kind("deadEnd", new() { ["deadEnd"] = 2 }, "A dead end", "stopsTrains"),
            Kind("deadEndStation", new() { ["deadEndStation"] = 1 }, "Dead-end station", "canLockOrCollide"),
            Kind("ringOfBlocks", new() { ["ringOfBlocks"] = 1 }, "Ring of blocks", "canLockOrCollide"),
        },
        notCheckedBecause = (string?)null,
    });

    public static FakeLedgerApi WithARailDesignRiskOfUnnamedTrains()
    {
        FakeLedgerApi api = Api();
        api.Answer(RailDesignRisksPath, new
        {
            risks = new[] { RailDesignRisk("ringOfBlocks", "block", new { name = "", metres = 12 }, [], trains: ["Iron Express", ""]) },
            kinds = new[] { Kind("ringOfBlocks", [], "Ring of blocks", "canLockOrCollide") },
            notCheckedBecause = (string?)null,
        });
        return api;
    }

    private static object CoalMineAt(double metres) => new { name = "Coal Mine", metres };

    private static object RailDesignRisk(
        string kind, string site, object? nearestStation, object[] numbers, bool unused = false, string[]? trains = null) => new
        {
            kind,
            site,
            sitsAt = "track-9",
            tracks = new[] { "track-9" },
            signalsInError = Array.Empty<string>(),
            position = new { x = 1250.25, y = -30.4, z = 4 },
            numbers,
            unused,
            trains = trains ?? [],
            signals = Array.Empty<string>(),
            nearestStation,
        };
}
