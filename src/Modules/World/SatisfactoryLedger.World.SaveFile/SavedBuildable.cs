using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public abstract record SavedBuildable(BuildableId Id, string ClassName)
{
    public SavedPosition? Position { get; init; }

    public double Yaw { get; init; }

    public IReadOnlyDictionary<string, decimal>? Stock { get; init; }

    public IReadOnlySet<string>? Burns { get; init; }

    public SavedDroneRoute? Drone { get; init; }
}