namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record QueueingResult(DronePortReferenceResult Port, decimal Seconds);
