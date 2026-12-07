namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record MachineAnswer(
    string Id,
    string Building,
    string? Recipe,
    string Status,
    double UtilisationPercent,
    IReadOnlyDictionary<string, int>? ShortOf,
    IReadOnlyDictionary<string, int>? BlockedOn,
    string? OnStock,
    double? StockMinutes,
    Metres? PositionMetres);
