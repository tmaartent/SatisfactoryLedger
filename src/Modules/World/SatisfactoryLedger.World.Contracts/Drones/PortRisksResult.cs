namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record PortRisksResult(DronePortResult Port, IReadOnlyList<int> RiskIndexes);
