using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedWorld(
    SaveInfo Info,
    IReadOnlyList<SavedBuildable> Buildables,
    IReadOnlyList<Connection> Connections,
    IReadOnlyList<UnsupportedBuildables> Unsupported)
{
    public IReadOnlyDictionary<string, decimal> DepotStock { get; init; } = new Dictionary<string, decimal>();

    public IReadOnlyList<(BuildableId A, BuildableId B)> PipeLinks { get; init; } = [];

    public IReadOnlyList<SavedSign> Signs { get; init; } = [];

    public SavedRails Rails { get; init; } = SavedRails.None;
}