namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record TraceStepAnswer(string Building, string? Recipe, int Machines, IReadOnlyList<string> Ids, string? ShortOf, string? CannotLeave, double PerMinute);
