using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public static class RailDesignRisks
{
    private const double NotJoinedWithinMetres = 1;

    public static RailDesignRiskReport Find(RailLayout layout)
    {
        Dictionary<RailDesignRiskKind, int> rank = RailDesignRiskKinds.InOrder
            .Select((kind, place) => (Kind: kind, Place: place))
            .ToDictionary(entry => entry.Kind, entry => entry.Place);
        HashSet<BuildableId> onUnused = [.. layout.Networks.Where(network => !layout.TrainsStoppingOn(network).Any()).SelectMany(network => network.Tracks).Select(track => track.Id)];
        return new RailDesignRiskReport(
            [.. SignalErrors.Of(layout).Concat(TrackEndRisks(layout)).Concat(SignalPatterns.Of(layout)).Concat(StationRisks.Of(layout)).Concat(StructuralDeadlocks.Of(layout)).Select(risk => risk with { Unused = risk.Tracks.Any(onUnused.Contains) }).OrderBy(risk => rank[risk.Kind]).ThenBy(risk => risk.SitsAt.Id, StringComparer.Ordinal)],
            new Dictionary<RailDesignRiskKind, string>());
    }

    private static IEnumerable<RailDesignRisk> TrackEndRisks(RailLayout layout)
    {
        HashSet<TrackEnd> closed = [.. layout.BufferStops.Select(stop => stop.End)];
        List<(TrackEnd End, PointInMetres At)> open =
        [
            .. layout.Tracks
                .SelectMany(track => new[] { new TrackEnd(track.Id, 0), new TrackEnd(track.Id, 1) })
                .Where(end => !layout.IsJoined(end) && !closed.Contains(end))
                .Select(end => (end, layout.PlaceOf(end).At)),
        ];
        HashSet<TrackEnd> paired = [];
        var nearest = open
            .SelectMany((first, place) => open.Skip(place + 1).Select(second => (First: first, Second: second, Gap: Distance(first.At, second.At))))
            .Where(pair => pair.First.End.Track != pair.Second.End.Track && pair.Gap <= NotJoinedWithinMetres)
            .OrderBy(pair => pair.Gap);
        foreach (var pair in nearest.Where(pair => !paired.Contains(pair.First.End) && !paired.Contains(pair.Second.End)))
        {
            paired.Add(pair.First.End);
            paired.Add(pair.Second.End);
            yield return new RailDesignRisk(
                RailDesignRiskKind.TrackEndsNotJoined,
                RailRiskSite.TrackEnd,
                pair.First.End.Track,
                [pair.First.End.Track, pair.Second.End.Track],
                [],
                [new DesignRiskNumber("gap", Metres: pair.Gap)],
                Midway(pair.First.At, pair.Second.At),
                Unused: false);
        }

        foreach ((TrackEnd end, PointInMetres at) in open.Where(end => !paired.Contains(end.End)))
        {
            yield return new RailDesignRisk(RailDesignRiskKind.DeadEnd, RailRiskSite.TrackEnd, end.Track, [end.Track], [], [], at, Unused: false);
        }
    }

    private static double Distance(PointInMetres a, PointInMetres b)
    {
        PointInMetres between = new(b.X - a.X, b.Y - a.Y, b.Z - a.Z);
        return Math.Sqrt(between.Dot(between));
    }

    private static PointInMetres Midway(PointInMetres a, PointInMetres b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2);
}
