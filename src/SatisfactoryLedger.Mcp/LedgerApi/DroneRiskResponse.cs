namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DroneRiskResponse(string Kind, DronePortReferenceResponse Port, IReadOnlyList<DesignRiskNumber> Numbers);
