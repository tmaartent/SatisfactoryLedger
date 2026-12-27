namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneResult(string Id, DronePortReferenceResult Home, DronePortReferenceResult? PairedWith, QueueingResult? Queueing, IReadOnlyList<int> RiskIndexes);
