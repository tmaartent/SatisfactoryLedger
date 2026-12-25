namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneLayoutDocument(
    IReadOnlyList<DronePortDocument> Ports,
    IReadOnlyList<DroneDocument> Drones,
    IReadOnlyDictionary<string, decimal>? FuelMetresPerSecond = null);
