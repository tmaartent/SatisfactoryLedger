namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class RailLayout
{
    private readonly Dictionary<BuildableId, Track> byId;

    private readonly IReadOnlyCollection<TrackJoin> joins;

    private readonly ILookup<TrackEnd, TrackEnd> joinedTo;

    private readonly HashSet<(TrackEnd, TrackEnd)> acrossSignals;

    private readonly Dictionary<BuildableId, TrainStation> stationAt;

    private readonly Dictionary<BuildableId, Block> blockOf;

    private readonly Dictionary<BuildableId, RailNetwork> networkOf;

    private readonly Signalling signalling;

    private readonly Lazy<RoutePrediction> routes;

    private readonly Dictionary<Train, Route> routeOf = [];

    public RailLayout(
        IReadOnlyCollection<Track> tracks,
        IReadOnlyCollection<TrackJoin> joins,
        IReadOnlyCollection<Signal> signals,
        IReadOnlyCollection<TrainStation> stations,
        IReadOnlyCollection<BufferStop> bufferStops,
        IReadOnlyCollection<Train> trains)
    {
        HashSet<BuildableId> spare = SparePieces.Of(tracks, joins, bufferStops);
        if (spare.Count > 0)
        {
            bool Kept(TrackEnd end) => !spare.Contains(end.Track);
            tracks = [.. tracks.Where(track => !spare.Contains(track.Id))];
            joins = [.. joins.Where(join => Kept(join.A) && Kept(join.B))];
            signals = [.. signals.Select(signal => signal with { Guarded = [.. signal.Guarded.Where(Kept)], Observed = [.. signal.Observed.Where(Kept)] })];
        }

        byId = tracks.ToDictionary(track => track.Id);
        this.joins = joins;
        joinedTo = joins
            .SelectMany(join => new[] { (End: join.A, Joined: join.B), (End: join.B, Joined: join.A) })
            .ToLookup(join => join.End, join => join.Joined);
        Tracks = tracks;
        Signals = signals;
        BufferStops = [.. bufferStops.Where(stop => byId.ContainsKey(stop.End.Track))];
        Trains = trains;
        stationAt = stations
            .Where(station => station.Identifier is not null)
            .GroupBy(station => station.Identifier!)
            .ToDictionary(group => group.Key, group => group.First());
        acrossSignals =
        [
            .. signals.SelectMany(signal => signal.Guarded.SelectMany(guarded => signal.Observed.SelectMany(observed => new[] { (guarded, observed), (observed, guarded) }))),
        ];
        Networks = NetworksOf(tracks, joins, signals, stations, acrossSignals);
        networkOf = Networks
            .SelectMany(network => network.Tracks.Select(track => (track.Id, Network: network)))
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        Switches =
        [
            .. joins.SelectMany(join => new[] { (End: join.A, Branch: join.B), (End: join.B, Branch: join.A) })
                .GroupBy(join => join.End, join => join.Branch)
                .Where(end => end.Count() > 1)
                .Select(end => new Switch(end.Key, [.. end]))
                .OrderBy(junction => junction.End.Track.Id, StringComparer.Ordinal)
                .ThenBy(junction => junction.End.Index),
        ];
        Blocks = [.. Networks.SelectMany(network => network.Blocks)];
        blockOf = Blocks
            .SelectMany(block => block.Tracks.Select(track => (track.Id, Block: block)))
            .ToDictionary(entry => entry.Id, entry => entry.Block);
        signalling = new Signalling(this);
        routes = new Lazy<RoutePrediction>(() => new RoutePrediction(
            byId,
            joinedTo,
            stations.Select(station => station.Track).ToHashSet(),
            EntryOf,
            MayPass));
    }

    public IReadOnlyCollection<Track> Tracks { get; }

    public IReadOnlyCollection<Signal> Signals { get; }

    public IReadOnlyList<Signal> SignalsOnTrack => signalling.OnTrack;

    public IReadOnlyList<RunOfTrack> Runs => signalling.Runs;

    public IReadOnlyList<RailNetwork> Networks { get; }

    public IReadOnlyList<Block> Blocks { get; }

    public IReadOnlyList<Switch> Switches { get; }

    public IReadOnlyList<BufferStop> BufferStops { get; }

    public IReadOnlyCollection<Train> Trains { get; }

    public RailNetwork? NetworkOf(BuildableId track) => networkOf.GetValueOrDefault(track);

    public IEnumerable<Train> TrainsStoppingOn(RailNetwork network) =>
        Trains.Where(train => TimetableOf(train).Any(stop => stop is not null && network.Stations.Contains(stop)));

    public bool IsUnused(RailNetwork network) => !TrainsStoppingOn(network).Any();

    public IReadOnlyList<TrainStation?> TimetableOf(Train train) =>
        [.. train.Timetable.Select(identifier => stationAt.GetValueOrDefault(identifier))];

    public Route RouteOf(Train train)
    {
        if (!routeOf.TryGetValue(train, out Route? route))
        {
            route = RouteFound(train);
            routeOf[train] = route;
        }

        return route;
    }

    public RunOfTrack RunOf(Track track) => signalling.RunOf(track);

    public IReadOnlyList<Signal> EntriesOf(Block block) => signalling.EntriesOf(block);

    internal IReadOnlyList<Signal> EntriesOf(RunOfTrack run) => signalling.EntriesOf(run);

    public bool HoldsAStation(Block block) => signalling.HoldsAStation(block);

    public bool MayPass(TrackEnd leaving, TrackEnd entering) => signalling.MayPass(leaving, entering);

    private Route RouteFound(Train train)
    {
        List<Leg> legs = [];
        List<UnpredictableLeg> unpredictable = [];
        IReadOnlyList<TrainStation?> stops = TimetableOf(train);
        for (int stop = 0; stops.Count > 1 && stop < stops.Count; stop++)
        {
            TrainStation? from = stops[stop];
            TrainStation? to = stops[(stop + 1) % stops.Count];
            if (!TrainErrors.CanDriveItself(train))
            {
                unpredictable.Add(new UnpredictableLeg(from, to, LegProblem.InvalidLocomotivePlacement));
                continue;
            }

            if (from is null || to is null)
            {
                unpredictable.Add(new UnpredictableLeg(from, to, LegProblem.NoTrainStation));
                continue;
            }

            (IReadOnlyList<Track>? tracks, LegProblem? problem) = routes.Value.Between(from, to, train.IsTwoHeaded);
            if (tracks is null)
            {
                unpredictable.Add(new UnpredictableLeg(from, to, problem!.Value));
                continue;
            }

            legs.Add(new Leg(from, to, tracks, BlocksAlong(tracks), problem));
        }

        return new Route(legs, unpredictable);
    }

    public TrackEndPlace PlaceOf(TrackEnd end)
    {
        return new TrackEndPlace(EndAt(end), Inward(end).Negated());
    }

    public PointInMetres PlaceOf(TrainStation station)
    {
        ArgumentNullException.ThrowIfNull(station);
        return MiddleOf(station.Track);
    }

    public PointInMetres PlaceOf(Platform platform)
    {
        ArgumentNullException.ThrowIfNull(platform);
        return MiddleOf(platform.Track);
    }

    public IReadOnlyDictionary<BuildableId, Track> TracksById => byId;

    public Block BlockOf(Track track) => blockOf[track.Id];

    public bool IsJoined(TrackEnd end) => joinedTo.Contains(end);

    public IEnumerable<TrackEnd> JoinedTo(TrackEnd end) => joinedTo[end];

    public IEnumerable<TrackEnd> JoinedWithinItsBlock(TrackEnd end) => joinedTo[end].Where(joined => !acrossSignals.Contains((end, joined)));

    public IReadOnlyDictionary<Block, int> BlockColours(int colours) => Rails.BlockColours.Of(
        Blocks,
        joins
            .Where(join => blockOf.ContainsKey(join.A.Track) && blockOf.ContainsKey(join.B.Track) && blockOf[join.A.Track] != blockOf[join.B.Track])
            .SelectMany(join => new[] { (From: blockOf[join.A.Track], To: blockOf[join.B.Track]), (From: blockOf[join.B.Track], To: blockOf[join.A.Track]) })
            .ToLookup(pair => pair.From, pair => pair.To),
        colours);

    public SignalFacing? FacingOf(Signal signal)
    {
        if (signal.Observed.FirstOrDefault(end => byId.ContainsKey(end.Track)) is { } into)
        {
            return new SignalFacing(EndAt(into), Inward(into));
        }

        if (signal.Guarded.FirstOrDefault(end => byId.ContainsKey(end.Track)) is { } from)
        {
            return new SignalFacing(EndAt(from), Inward(from).Negated());
        }

        return null;
    }

    private List<Block> BlocksAlong(IReadOnlyList<Track> tracks)
    {
        List<Block> blocks = [];
        foreach (Block block in tracks.Select(track => blockOf[track.Id]))
        {
            if (blocks.Count == 0 || blocks[^1] != block)
            {
                blocks.Add(block);
            }
        }

        return blocks;
    }

    internal TrackEnd EntryOf(TrainStation station)
    {
        bool arrivesAtTheStart = Inward(new TrackEnd(station.Track, 0)).Dot(station.Facing) <= 0;
        return new TrackEnd(station.Track, arrivesAtTheStart ? 0 : 1);
    }

    private PointInMetres MiddleOf(BuildableId track) => EndAt(new TrackEnd(track, 0)).MidwayTo(EndAt(new TrackEnd(track, 1)));

    private PointInMetres EndAt(TrackEnd end)
    {
        IReadOnlyList<CurvePoint> curve = byId[end.Track].Curve;
        return end.Index == 0 ? curve[0].Location : curve[^1].Location;
    }

    private PointInMetres Inward(TrackEnd end)
    {
        IReadOnlyList<CurvePoint> curve = byId[end.Track].Curve;
        return (end.Index == 0 ? curve[0].LeaveTangent : curve[^1].ArriveTangent.Negated()).Normalised();
    }

    private static List<RailNetwork> NetworksOf(
        IReadOnlyCollection<Track> tracks,
        IReadOnlyCollection<TrackJoin> joins,
        IReadOnlyCollection<Signal> signals,
        IReadOnlyCollection<TrainStation> stations,
        HashSet<(TrackEnd, TrackEnd)> acrossSignals)
    {
        HashSet<TrackEnd> intoPathBlocks = [.. signals.Where(signal => signal.Kind == SignalKind.Path).SelectMany(signal => signal.Observed)];
        ILookup<BuildableId, BuildableId> joined = Joined(joins);
        ILookup<BuildableId, BuildableId> joinedWithinBlocks = Joined(joins.Where(join => !acrossSignals.Contains((join.A, join.B))));

        return
        [
            .. FloodOf(tracks, joined)
                .Select(network => new RailNetwork(
                    network,
                    [
                        .. FloodOf(network, joinedWithinBlocks)
                            .Select(block => new Block(block, block.Any(track => TrackEnd.BothOf(track.Id).Any(intoPathBlocks.Contains))))
                            .OrderBy(block => block.Tracks[0].Id.Id, StringComparer.Ordinal),
                    ],
                    [.. stations.Where(station => network.Any(track => track.Id == station.Track))]))
                .OrderByDescending(network => network.Tracks.Count)
                .ThenBy(network => network.Tracks[0].Id.Id, StringComparer.Ordinal),
        ];
    }

    private static ILookup<BuildableId, BuildableId> Joined(IEnumerable<TrackJoin> joins) => joins
        .SelectMany(join => new[] { (From: join.A.Track, To: join.B.Track), (From: join.B.Track, To: join.A.Track) })
        .ToLookup(join => join.From, join => join.To);

    private static List<List<Track>> FloodOf(IReadOnlyCollection<Track> tracks, ILookup<BuildableId, BuildableId> joined)
    {
        Dictionary<BuildableId, Track> byId = tracks.ToDictionary(track => track.Id);
        HashSet<BuildableId> placed = [];
        List<List<Track>> groups = [];
        foreach (Track start in tracks.Where(track => !placed.Contains(track.Id)))
        {
            List<BuildableId> group = [start.Id];
            placed.Add(start.Id);
            for (int next = 0; next < group.Count; next++)
            {
                group.AddRange(joined[group[next]].Where(byId.ContainsKey).Where(placed.Add));
            }

            groups.Add([.. group.Select(id => byId[id]).OrderBy(track => track.Id.Id, StringComparer.Ordinal)]);
        }

        return groups;
    }
}
