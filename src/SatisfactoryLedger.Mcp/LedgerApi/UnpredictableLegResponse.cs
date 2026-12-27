namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record UnpredictableLegResponse(StopResponse? From, StopResponse? To, string WhyText);
