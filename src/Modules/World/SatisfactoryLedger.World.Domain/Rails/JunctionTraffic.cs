namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed class JunctionTraffic
{
    private const double CoveredWithin = 1;

    private readonly RailLayout layout;

    private readonly Dictionary<BuildableId, Track> byId;

    private readonly List<(Train Train, HashSet<Track> Tracks)> routes;

    private readonly Dictionary<Track, IReadOnlyList<PointInMetres>> lines = [];

    private readonly Dictionary<Track, HashSet<Track>> crossers = [];

    public JunctionTraffic(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        this.layout = layout;
        byId = layout.Tracks.ToDictionary(track => track.Id);
        routes = [.. trains.Select(routed => (routed.Train, routed.Route.Legs.SelectMany(leg => leg.Tracks).ToHashSet()))];
    }

    public bool HeldUpBy(Train train, TrainStanding standing) => StopsInTheRoom(train, standing) && TailIsInTheWay(train, standing);

    private bool StopsInTheRoom(Train train, TrainStanding standing) =>
        standing.Ahead is not { } ahead || OthersThan(train).Any(tracks => tracks.Overlaps(ahead.Tracks));

    private bool TailIsInTheWay(Train train, TrainStanding standing)
    {
        List<TrackSpan> inPathBlocks = [.. standing.Tail.Where(span => layout.BlockOf(byId[span.Track]).IsPathBlock)];
        List<Track> tail = [.. inPathBlocks.Select(span => byId[span.Track])];
        HashSet<Track> ownRoute = routes.First(route => route.Train.Id == train.Id).Tracks;
        HashSet<Track> otherBranches = [.. inPathBlocks.SelectMany(BranchesAtSwitchesUnder).Where(branch => !ownRoute.Contains(branch))];
        return OthersThan(train)
            .Where(tracks => !tracks.Overlaps(standing.Room))
            .Any(tracks => tracks.Overlaps(otherBranches) || tail.Any(inTail => tracks.Contains(inTail) || tracks.Overlaps(CrossersOf(inTail))));
    }

    private IEnumerable<Track> BranchesAtSwitchesUnder(TrackSpan span)
    {
        double rear = Math.Min(span.FromMetres, span.ToMetres);
        double front = Math.Max(span.FromMetres, span.ToMetres);
        IEnumerable<TrackEnd> covered = TrackEnd.BothOf(span.Track)
            .Where(end => end.Index == 0 ? rear <= CoveredWithin : front >= byId[span.Track].LengthMetres - CoveredWithin);
        foreach (TrackEnd end in covered)
        {
            List<TrackEnd> across = [.. layout.JoinedTo(end)];
            HashSet<BuildableId> atPoint = [.. across.Select(joined => joined.Track), .. across.SelectMany(layout.JoinedTo).Select(joined => joined.Track)];
            atPoint.Remove(span.Track);
            if (atPoint.Count >= 2)
            {
                foreach (BuildableId branch in atPoint.Where(byId.ContainsKey))
                {
                    yield return byId[branch];
                }
            }
        }
    }

    private HashSet<Track> CrossersOf(Track track)
    {
        if (!crossers.TryGetValue(track, out HashSet<Track>? crossing))
        {
            IReadOnlyList<PointInMetres> line = LineOf(track);
            crossers[track] = crossing = [.. layout.Tracks.Where(other => other != track && TrackCrossings.Cross(line, LineOf(other)))];
        }

        return crossing;
    }

    private IEnumerable<HashSet<Track>> OthersThan(Train train) =>
        routes.Where(route => route.Train.Id != train.Id).Select(route => route.Tracks);

    private IReadOnlyList<PointInMetres> LineOf(Track track) =>
        lines.TryGetValue(track, out IReadOnlyList<PointInMetres>? line) ? line : lines[track] = track.Polyline();
}
