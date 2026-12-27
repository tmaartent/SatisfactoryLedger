namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record LegResponse(StopResponse From, StopResponse To, double LengthMetres, string? ProblemText);
