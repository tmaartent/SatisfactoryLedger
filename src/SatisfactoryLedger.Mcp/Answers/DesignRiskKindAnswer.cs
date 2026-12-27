namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRiskKindAnswer(string Kind, string Title, string? Order, int Count, string? NotCheckedBecause);
