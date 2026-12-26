namespace SatisfactoryLedger.World.Drones;

internal sealed record PortRisksResponse(DronePortResponse Port, bool CanRefuel, IReadOnlyList<int> RiskIndexes);
