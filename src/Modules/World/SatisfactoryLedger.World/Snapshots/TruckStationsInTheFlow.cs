using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Snapshots;

internal static class TruckStationsInTheFlow
{
    public static IReadOnlyDictionary<BuildableId, StationInTheFlow> Of(SnapshotDocument snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.VehiclePaths is not { } paths)
        {
            return new Dictionary<BuildableId, StationInTheFlow>();
        }

        Dictionary<string, BuildableDocument> buildables = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        var stations = new Stations(snapshot.ToWorldGraph());
        return paths.Stations
            .Where(station => buildables.ContainsKey(station.Id))
            .ToDictionary(station => BuildableId.Of(station.Id), station => StationOf(buildables[station.Id], stations));
    }

    private static StationInTheFlow StationOf(BuildableDocument station, Stations stations) => new(
        station.Burns?.Select(ItemId.Of).ToList(),
        station.Stock?.ToDictionary(entry => ItemId.Of(entry.Key), entry => entry.Value),
        stations.BeltsBring(new Station.Truck(BuildableId.Of(station.Id))));
}
