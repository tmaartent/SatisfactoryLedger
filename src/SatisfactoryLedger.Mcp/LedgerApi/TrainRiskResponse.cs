namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TrainRiskResponse(
    string Kind,
    IReadOnlyList<string> Trains,
    StopResponse? From,
    StopResponse? To,
    string SitsAt,
    IReadOnlyList<string> Tracks,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    IReadOnlyList<string> HeldUp);
