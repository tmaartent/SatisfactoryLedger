namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DroneResponse(DronePortResponse Home, DronePortResponse? PairedWith, QueueingResponse? Queueing, IReadOnlyList<int> RiskIndexes);
