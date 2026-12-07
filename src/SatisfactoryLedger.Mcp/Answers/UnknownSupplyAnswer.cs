namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record UnknownSupplyAnswer(string Id, string Building, IReadOnlyDictionary<string, double> DeliversPerMinute, Metres? PositionMetres);
