namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TraceGroupResponse(string ClassName, string? Recipe, int Count, double PerMinute, IReadOnlyList<string> Ids, PositionDocument? Position);
