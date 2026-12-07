namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record SnapshotSummaryResponse(string Id, string SessionName, DateTimeOffset SavedAt, string Analysis);
