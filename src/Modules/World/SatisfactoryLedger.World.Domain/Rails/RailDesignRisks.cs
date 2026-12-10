using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public static class RailDesignRisks
{
    private const double NotJoinedWithinMetres = 1;

    private const double LyingOnATrackWithinMetres = 2;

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
                .SelectMany(track => TrackEnd.BothOf(track.Id))
                .Where(end => !layout.IsJoined(end) && !closed.Contains(end))
                .Select(end => (end, layout.PlaceOf(end).At)),
        ];
        HashSet<TrackEnd> paired = [];
        var nearest = open
            .SelectMany((first, place) => open.Skip(place + 1).Select(second => (First: first, Second: second, Gap: first.At.DistanceTo(second.At))))
            .Where(pair => pair.First.End.Track != pair.Second.End.Track && pair.Gap <= NotJoinedWithinMetres)
            .OrderBy(pair => pair.Gap);
        foreach (var pair in nearest.Where(pair => !paired.Contains(pair.First.End) && !paired.Contains(pair.Second.End)))
        {
            paired.Add(pair.First.End);
            paired.Add(pair.Second.End);
            yield return RailDesignRisk.Found(
                RailDesignRiskKind.TrackEndsNotJoined,
                RailRiskSite.TrackEnd,
                pair.First.End.Track,
                [pair.First.End.Track, pair.Second.End.Track],
                pair.First.At.MidwayTo(pair.Second.At),
                [new DesignRiskNumber("gap", Metres: pair.Gap)]);
        }

        Dictionary<BuildableId, Track> tracks = layout.Tracks.ToDictionary(track => track.Id);
        foreach ((TrackEnd end, PointInMetres at) in open.Where(end => !paired.Contains(end.End) && !LiesOnAnotherTrack(layout, tracks[end.End.Track])))
        {
            yield return RailDesignRisk.Found(RailDesignRiskKind.DeadEnd, RailRiskSite.TrackEnd, end.Track, [end.Track], at);
        }
    }

    private static bool LiesOnAnotherTrack(RailLayout layout, Track track)
    {
        IReadOnlyList<PointInMetres> line = track.Polyline();
        List<List<(PointInMetres From, PointInMetres To)>> near =
        [
            .. layout.Tracks
                .Where(other => other.Id != track.Id)
                .Select(other => other.Polyline().Zip(other.Polyline().Skip(1)).ToList())
                .Where(pieces => pieces.Any(piece => line[0].DistanceToSegment(piece.First, piece.Second) <= track.LengthMetres + LyingOnATrackWithinMetres)),
        ];
        return near.Count > 0 && line.All(point => near.Any(pieces => pieces.Any(piece => point.DistanceToSegment(piece.From, piece.To) <= LyingOnATrackWithinMetres)));
    }
}
