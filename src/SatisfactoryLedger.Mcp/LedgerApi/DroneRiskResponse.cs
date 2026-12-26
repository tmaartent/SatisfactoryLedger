namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DroneRiskResponse(string Kind, DronePortResponse Port, IReadOnlyList<DesignRiskNumber> Numbers);
