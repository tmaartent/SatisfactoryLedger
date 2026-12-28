namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DroneResponse(DronePortReferenceResponse Home, DronePortReferenceResponse? PairedWith, QueueingResponse? Queueing, IReadOnlyList<int> RiskIndexes);
