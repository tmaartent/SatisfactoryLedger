namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneDocument(
    string Id,
    string Home,
    string? Fuel,
    IReadOnlyDictionary<string, decimal> EnergyLeftMegajoules,
    QueueingDocument? Queueing);
