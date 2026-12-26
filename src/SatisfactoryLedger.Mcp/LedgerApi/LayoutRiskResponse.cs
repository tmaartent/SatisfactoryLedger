namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record LayoutRiskResponse(
    string Kind,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    bool Unused,
    IReadOnlyList<string>? Trains,
    string? Station,
    NearestStationResponse? NearestStation);
