namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TrainRiskResponse(
    string Kind,
    IReadOnlyList<string> Trains,
    StopResponse? From,
    StopResponse? To,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    IReadOnlyList<string> HeldUp);
