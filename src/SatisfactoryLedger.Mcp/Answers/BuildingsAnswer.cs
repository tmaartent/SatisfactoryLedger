namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record BuildingsAnswer(string Building, string? Recipe, int Count, double? PerMinute, IReadOnlyList<string> Ids, Metres? PositionMetres);
