namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record DroneFlight(BuildableId Home, DroneRoute Route)
{
    public BuildableId Paired => Route.Paired;
}
