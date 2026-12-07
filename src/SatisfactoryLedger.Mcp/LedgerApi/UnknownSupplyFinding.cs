namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record UnknownSupplyFinding(string Id, string ClassName, IReadOnlyDictionary<string, double> Delivered, PositionDocument? Position);
