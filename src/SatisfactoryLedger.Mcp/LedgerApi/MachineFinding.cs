namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record MachineFinding(
    string Id,
    string ClassName,
    string? Recipe,
    double Utilisation,
    string Limit,
    PositionDocument? Position,
    IReadOnlyDictionary<string, double>? StarvedOf,
    IReadOnlyDictionary<string, double>? BlockedOn,
    string? OnStock,
    double? StockMinutes);
