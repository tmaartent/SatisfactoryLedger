namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record UnusedSupplyFinding(string Id, string ClassName, string Item, double Offered, double Delivered, PositionDocument? Position);
