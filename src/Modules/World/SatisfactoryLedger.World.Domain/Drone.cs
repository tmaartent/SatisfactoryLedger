namespace SatisfactoryLedger.World.Domain;

public sealed record Drone(BuildableId Home, BuildableId Paired, DroneRoute? Route);