using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedDronePort(BuildableId Id, string ClassName, string Name, PointInMetres Place, double Yaw)
{
    public bool HasPowerLine { get; init; }

    public IReadOnlyList<string> FuelInSlot { get; init; } = [];

    public BuildableId? FuelBelt { get; init; }

    public BuildableId? CargoBelt { get; init; }

    public IReadOnlyDictionary<string, decimal> ToSend { get; init; } = new Dictionary<string, decimal>();

    public SavedDroneRoute? Route { get; init; }
}
