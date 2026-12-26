using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Risks;

public sealed record NearestStation(string Name, double Metres)
{
    internal static NearestStation? To(PointInMetres? place, IEnumerable<(string Name, PointInMetres At)> stations) =>
        place is null
            ? null
            : stations
                .Select(station => new NearestStation(station.Name, place.DistanceTo(station.At)))
                .OrderBy(station => station.Metres)
                .ThenBy(station => station.Name, StringComparer.Ordinal)
                .FirstOrDefault();
}
