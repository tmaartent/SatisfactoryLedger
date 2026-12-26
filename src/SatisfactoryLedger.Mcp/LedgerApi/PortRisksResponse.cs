namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record PortRisksResponse(
    DronePortResponse Port,
    DronePortResponse? PairedWith,
    double? FlatDistanceMetres,
    bool CanRefuel,
    IReadOnlyList<int> RiskIndexes);
