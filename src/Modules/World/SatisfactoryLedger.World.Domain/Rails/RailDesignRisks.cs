using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Rails;

public static class RailDesignRisks
{
    private const double NotJoinedWithinMetres = 1;

    private static readonly IComparer<RailDesignRisk> ByTheBuildableItSitsAt =
        Comparer<RailDesignRisk>.Create((first, second) => StringComparer.Ordinal.Compare(first.SitsAt.Id, second.SitsAt.Id));

    public static RiskReport<RailDesignRiskKind, RailDesignRisk> Find(RailLayout layout)
    {
        HashSet<RailNetwork> unused = [.. layout.Networks.Where(layout.IsUnused)];
        Dictionary<BuildableId, RailNetwork> networkOf = layout.Networks
            .SelectMany(network => network.Tracks.Select(track => (track.Id, Network: network)))
            .ToDictionary(track => track.Id, track => track.Network);
        return RailDesignRiskKinds.Ranking.Checked(
            SignalErrors.Of(layout).Concat(TrackEndRisks(layout)).Concat(SignalPatterns.Of(layout)).Concat(StationRisks.Of(layout)).Concat(StructuralDeadlocks.Of(layout))
                .Select(risk => (Risk: risk, Networks: risk.Tracks.Select(track => networkOf.GetValueOrDefault(track)).OfType<RailNetwork>().Distinct().ToList()))
                .Select(found => found.Risk with
                {
                    Unused = found.Networks.Exists(unused.Contains),
                    NearestStation = NearestStation.To(
                        found.Risk.Place,
                        found.Networks.SelectMany(network => network.Stations).Select(station => (station.Name, layout.PlaceOf(station)))),
                }),
            ByTheBuildableItSitsAt);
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

        foreach ((TrackEnd end, PointInMetres at) in open.Where(end => !paired.Contains(end.End)))
        {
            yield return RailDesignRisk.Found(RailDesignRiskKind.DeadEnd, RailRiskSite.TrackEnd, end.Track, [end.Track], at);
        }
    }
}
