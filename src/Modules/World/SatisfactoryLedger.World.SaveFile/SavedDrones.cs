namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedDrones(IReadOnlyList<SavedDronePort> Ports, IReadOnlyList<SavedDrone> Drones)
{
    public static SavedDrones None { get; } = new([], []);
}
