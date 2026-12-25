namespace SatisfactoryLedger.World.Drones;

internal sealed record PortRisksResponse(DronePortResponse Port, IReadOnlyList<int> RiskIndexes);
