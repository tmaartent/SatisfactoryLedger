namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record PortRisksResult(DronePortResult Port, DronePortResult? PairedWith, decimal? FlatDistanceMetres, bool CanRefuel, IReadOnlyList<int> RiskIndexes);
