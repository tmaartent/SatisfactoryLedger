namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record FuelStopResponse(string Fuel, double NeededPerMinute, double CouldBringPerMinute);
