namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record PortRisksResult(
    DronePortResult Port,
    DronePortResult? PairedWith,
    decimal? FlatDistanceMetres,
    bool CanRefuel,
    IReadOnlyList<int> BasedIndexes,
    IReadOnlyList<int> FlyingInIndexes,
    IReadOnlyList<int> QueueingIndexes,
    IReadOnlyList<int> RiskIndexes);
