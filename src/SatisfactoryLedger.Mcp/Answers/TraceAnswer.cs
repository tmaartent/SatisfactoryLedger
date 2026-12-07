namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record TraceAnswer(string Building, string? Recipe, int Machines, int Traced, IReadOnlyList<TraceStartAnswer> Starts, string? Note);
