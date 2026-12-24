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
        ILookup<BuildableId, BuildableDocument> linesInto = snapshot.Connections
            .Where(connection => buildables.TryGetValue(connection.From, out BuildableDocument? from) && IsLineBeforeASorter(from))
            .ToLookup(connection => BuildableId.Of(connection.To), connection => buildables[connection.From]);
        return paths.Stations
            .Where(station => buildables.ContainsKey(station.Id))
            .ToDictionary(station => BuildableId.Of(station.Id), station => StationOf(buildables[station.Id], linesInto));
    }

    private static bool IsLineBeforeASorter(BuildableDocument buildable) =>
        buildable.Role == BuildableDocumentRole.Logistics && buildable.SortRules is not { Count: > 0 };

    private static StationInTheFlow StationOf(BuildableDocument station, ILookup<BuildableId, BuildableDocument> linesInto) => new(
        station.Burns?.Select(ItemId.Of).ToList(),
        station.Stock?.ToDictionary(entry => ItemId.Of(entry.Key), entry => entry.Value),
        LinesUpstream.Into(BuildableId.Of(station.Id), current => linesInto[current], line => BuildableId.Of(line.Id))
            .Where(line => line.Kind is not (LogisticsKind.Pipe or LogisticsKind.PipeJunction))
            .SelectMany(line => (line.Contents ?? new Dictionary<string, decimal>()).Where(entry => entry.Value > 0))
            .Select(entry => ItemId.Of(entry.Key))
            .ToHashSet());
}
