namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record PortRisksResponse(
    DronePortResponse Port,
    DronePortResponse? PairedWith,
    double? FlatDistanceMetres,
    bool CanRefuel,
    IReadOnlyList<int> BasedIndexes,
    IReadOnlyList<int> FlyingInIndexes,
    IReadOnlyList<int> QueueingIndexes,
    IReadOnlyList<int> RiskIndexes);
