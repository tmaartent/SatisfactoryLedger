namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record VehicleResponse(string Id, string Name, IReadOnlyList<VehicleStopResponse> Stops, IReadOnlyList<VehicleRiskResponse> Risks);
