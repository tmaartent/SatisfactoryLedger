namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DroneResponse(DronePortResponse Home, DronePortResponse? PairedWith, IReadOnlyList<int> RiskIndexes);
