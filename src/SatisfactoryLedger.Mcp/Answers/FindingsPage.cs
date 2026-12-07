namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record FindingsPage(string Kind, int Total, IReadOnlyList<object> Findings);
