namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed class JunctionTraffic
{
    private const double CoveredWithin = 1;

    private readonly RailLayout layout;

    private readonly Dictionary<BuildableId, Track> byId;

    private readonly List<(Train Train, HashSet<Track> Tracks)> routes;

    private readonly Dictionary<BuildableId, Route> routeOf;

    private readonly Dictionary<Track, IReadOnlyList<PointInMetres>> lines = [];

    private readonly Dictionary<Track, HashSet<Track>> crossers = [];

    private readonly ILookup<TrackEnd, Switch> switchesAt;

    public JunctionTraffic(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        this.layout = layout;
        byId = layout.Tracks.ToDictionary(track => track.Id);
        routes = [.. trains.Select(routed => (routed.Train, routed.Route.Legs.SelectMany(leg => leg.Tracks).ToHashSet()))];
        routeOf = trains.ToDictionary(routed => routed.Train.Id, routed => routed.Route);
        switchesAt = layout.Switches
            .SelectMany(atEnd => atEnd.Branches.Append(atEnd.End).Select(end => (End: end, Switch: atEnd)))
            .ToLookup(entry => entry.End, entry => entry.Switch);
    }

    public bool HeldUpBy(Train train, TrainStanding standing) => StopsInTheRoom(train, standing) && TailIsInTheWay(train, standing);

    private bool StopsInTheRoom(Train train, TrainStanding standing) =>
        standing.Ahead is not { } ahead || OthersThan(train).Any(tracks => tracks.Overlaps(ahead.Tracks));

    private bool TailIsInTheWay(Train train, TrainStanding standing)
    {
        List<TrackSpan> inPathBlocks = [.. standing.Tail.Where(span => layout.BlockOf(byId[span.Track]).IsPathBlock)];
        List<Track> tail = [.. inPathBlocks.Select(span => byId[span.Track])];
        HashSet<Track> ownLeg = [.. routeOf[train.Id].Legs.Where(leg => leg.From == standing.From && leg.To == standing.To).SelectMany(leg => leg.Tracks)];
        HashSet<Track> otherBranches = [.. inPathBlocks.SelectMany(BranchesAtSwitchesUnder).Where(branch => !ownLeg.Contains(branch))];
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
        return covered
            .SelectMany(end => switchesAt[end])
            .SelectMany(atEnd => atEnd.Branches.Append(atEnd.End))
            .Select(end => end.Track)
            .Where(track => track != span.Track && byId.ContainsKey(track))
            .Select(track => byId[track]);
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
