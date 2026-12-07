namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record MoreCapacityResponse(string Tier, int Lines, double Carries);