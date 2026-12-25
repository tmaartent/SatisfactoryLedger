using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedDrone(BuildableId Id, BuildableId Home)
{
    public string? Fuel { get; init; }

    public IReadOnlyDictionary<string, decimal> EnergyLeftMegajoules { get; init; } = new Dictionary<string, decimal>();

    public SavedQueueing? Queueing { get; init; }
}
