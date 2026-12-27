namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record RiskKindResponse(string Kind, string Title, string? Order, string? NotCheckedBecause);
