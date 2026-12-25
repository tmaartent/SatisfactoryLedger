namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record Drone(BuildableId Id, BuildableId Home)
{
    public Queueing? Queueing { get; init; }
}
