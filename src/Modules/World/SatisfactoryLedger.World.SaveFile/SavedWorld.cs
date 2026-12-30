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

    public SavedVehiclePaths VehiclePaths { get; init; } = SavedVehiclePaths.None;

    public SavedDrones Drones { get; init; } = SavedDrones.None;

    public IReadOnlyList<SavedLightweightPiece> LightweightPieces { get; init; } = [];

    public IReadOnlySet<string> DrawnClasses =>
        new HashSet<string>(
            [
                .. Buildables.Select(buildable => buildable.ClassName),
                .. Rails.Stations
                    .SelectMany(station => station.Platforms.Select(platform => platform.ClassName).Prepend(station.ClassName))
                    .OfType<string>(),
                .. VehiclePaths.Stations.Select(station => station.ClassName).OfType<string>(),
                .. Drones.Ports.Select(port => port.ClassName),
            ],
            StringComparer.Ordinal);
}