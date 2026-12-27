namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record DronePortResponse(
    string Name,
    DronePortReferenceResponse? PairedWith,
    double? FlatDistanceMetres,
    bool CanRefuel,
    IReadOnlyList<int> BasedIndexes,
    IReadOnlyList<int> FlyingInIndexes,
    IReadOnlyList<int> QueueingIndexes,
    IReadOnlyList<int> RiskIndexes);
