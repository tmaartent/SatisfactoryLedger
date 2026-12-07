namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record SnapshotAnswer(string Id, string World, DateTimeOffset SavedAt, string Analysis);
