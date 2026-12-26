namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneResult(string Id, DronePortResult Home, DronePortResult? PairedWith, QueueingResult? Queueing, IReadOnlyList<int> RiskIndexes);
