namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record PortRisksResult(DronePortResult Port, bool CanRefuel, IReadOnlyList<int> RiskIndexes);
