namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record BottleneckFinding(string Id, string ClassName, double Capacity, double Flow, double OfferedMore, PositionDocument? Position);
