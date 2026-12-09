namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class RailLayout
{
    private readonly Dictionary<BuildableId, Track> byId;

    private readonly IReadOnlyCollection<TrackJoin> joins;

    private readonly Dictionary<BuildableId, TrainStation> stationAt;

    private readonly Dictionary<BuildableId, Block> blockOf;

    private readonly RoutePrediction routes;

    public RailLayout(
        IReadOnlyCollection<Track> tracks,
        IReadOnlyCollection<TrackJoin> joins,
        IReadOnlyCollection<Signal> signals,
        IReadOnlyCollection<TrainStation> stations,
        IReadOnlyCollection<BufferStop> bufferStops,
        IReadOnlyCollection<Train> trains)
    {
        byId = tracks.ToDictionary(track => track.Id);
        this.joins = joins;
        Tracks = tracks;
        Signals = signals;
        BufferStops = [.. bufferStops.Where(stop => byId.ContainsKey(stop.End.Track))];
        Trains = trains;
        stationAt = stations
            .Where(station => station.Identifier is not null)
            .GroupBy(station => station.Identifier!)
            .ToDictionary(group => group.Key, group => group.First());
        Networks = NetworksOf(tracks, joins, signals, stations);
        Switches =
        [
            .. joins.SelectMany(join => new[] { (End: join.A, Branch: join.B), (End: join.B, Branch: join.A) })
                .GroupBy(join => join.End, join => join.Branch)
                .Where(end => end.Count() > 1)
                .Select(end => new Switch(end.Key, [.. end]))
                .OrderBy(junction => junction.End.Track.Id, StringComparer.Ordinal)
                .ThenBy(junction => junction.End.Index),
        ];
        blockOf = Networks
            .SelectMany(network => network.Blocks)
            .SelectMany(block => block.Tracks.Select(track => (track.Id, Block: block)))
            .ToDictionary(entry => entry.Id, entry => entry.Block);
        routes = new RoutePrediction(
            byId,
            joins.SelectMany(join => new[] { (End: join.A, Joined: join.B), (End: join.B, Joined: join.A) }).ToLookup(join => join.End, join => join.Joined),
            stations.Select(station => station.Track).ToHashSet(),
            EntryOf);
    }

    public IReadOnlyCollection<Track> Tracks { get; }

    public IReadOnlyCollection<Signal> Signals { get; }

    public IReadOnlyList<RailNetwork> Networks { get; }

    public IReadOnlyList<Switch> Switches { get; }

    public IReadOnlyList<BufferStop> BufferStops { get; }

    public IReadOnlyCollection<Train> Trains { get; }

    public IReadOnlyList<TrainStation> TimetableOf(Train train) =>
        [.. train.Timetable.Where(stationAt.ContainsKey).Select(identifier => stationAt[identifier])];

    public Route RouteOf(Train train)
    {
        List<Leg> legs = [];
        List<UnpredictableLeg> unpredictable = [];
        IReadOnlyList<BuildableId> stops = train.Timetable;
        for (int stop = 0; stops.Count > 1 && stop < stops.Count; stop++)
        {
            TrainStation? from = stationAt.GetValueOrDefault(stops[stop]);
            TrainStation? to = stationAt.GetValueOrDefault(stops[(stop + 1) % stops.Count]);
            if (from is null || to is null)
            {
                unpredictable.Add(new UnpredictableLeg(from, to, LegProblem.NoTrainStation));
                continue;
            }

            (IReadOnlyList<Track>? tracks, LegProblem why) = train.Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive)
                ? routes.Between(from, to, train.IsTwoHeaded)
                : (null, LegProblem.NoWay);
            if (tracks is null)
            {
                unpredictable.Add(new UnpredictableLeg(from, to, why));
                continue;
            }

            legs.Add(new Leg(from, to, tracks, BlocksAlong(tracks)));
        }

        return new Route(legs, unpredictable);
    }

    public TrackEndPlace PlaceOf(TrackEnd end)
    {
        PointInMetres inward = Inward(end);
        return new TrackEndPlace(EndAt(end), new PointInMetres(-inward.X, -inward.Y, -inward.Z));
    }

    public IReadOnlyDictionary<Block, int> BlockColours(int colours)
    {
        List<Block> blocks = [.. Networks.SelectMany(network => network.Blocks)];
        Dictionary<BuildableId, Block> blockOf = blocks
            .SelectMany(block => block.Tracks.Select(track => (track.Id, Block: block)))
            .ToDictionary(entry => entry.Id, entry => entry.Block);
        ILookup<Block, Block> meeting = joins
            .Where(join => blockOf.ContainsKey(join.A.Track) && blockOf.ContainsKey(join.B.Track) && blockOf[join.A.Track] != blockOf[join.B.Track])
            .SelectMany(join => new[] { (From: blockOf[join.A.Track], To: blockOf[join.B.Track]), (From: blockOf[join.B.Track], To: blockOf[join.A.Track]) })
            .ToLookup(pair => pair.From, pair => pair.To);
        Dictionary<Block, int> colourOf = [];
        foreach (Block block in blocks)
        {
            HashSet<int> taken = [.. meeting[block].Where(colourOf.ContainsKey).Select(neighbour => colourOf[neighbour])];
            colourOf[block] = Enumerable.Range(0, colours).Where(colour => !taken.Contains(colour)).DefaultIfEmpty(0).First();
        }

        return colourOf;
    }

    public SignalFacing? FacingOf(Signal signal)
    {
        if (signal.Observed.FirstOrDefault(end => byId.ContainsKey(end.Track)) is { } into)
        {
            return new SignalFacing(EndAt(into), Inward(into));
        }

        if (signal.Guarded.FirstOrDefault(end => byId.ContainsKey(end.Track)) is { } from)
        {
            PointInMetres outward = Inward(from);
            return new SignalFacing(EndAt(from), new PointInMetres(-outward.X, -outward.Y, -outward.Z));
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

    private TrackEnd EntryOf(TrainStation station)
    {
        PointInMetres along = Inward(new TrackEnd(station.Track, 0));
        bool arrivesAtTheStart = (along.X * station.Facing.X) + (along.Y * station.Facing.Y) + (along.Z * station.Facing.Z) >= 0;
        return new TrackEnd(station.Track, arrivesAtTheStart ? 0 : 1);
    }

    private PointInMetres EndAt(TrackEnd end)
    {
        IReadOnlyList<CurvePoint> curve = byId[end.Track].Curve;
        return end.Index == 0 ? curve[0].Location : curve[^1].Location;
    }

    private PointInMetres Inward(TrackEnd end)
    {
        IReadOnlyList<CurvePoint> curve = byId[end.Track].Curve;
        PointInMetres tangent = end.Index == 0
            ? curve[0].LeaveTangent
            : new PointInMetres(-curve[^1].ArriveTangent.X, -curve[^1].ArriveTangent.Y, -curve[^1].ArriveTangent.Z);
        double length = Math.Sqrt((tangent.X * tangent.X) + (tangent.Y * tangent.Y) + (tangent.Z * tangent.Z));
        return length == 0 ? tangent : new PointInMetres(tangent.X / length, tangent.Y / length, tangent.Z / length);
    }

    private static List<RailNetwork> NetworksOf(
        IReadOnlyCollection<Track> tracks,
        IReadOnlyCollection<TrackJoin> joins,
        IReadOnlyCollection<Signal> signals,
        IReadOnlyCollection<TrainStation> stations)
    {
        HashSet<(TrackEnd, TrackEnd)> acrossSignals =
        [
            .. signals.SelectMany(signal => signal.Guarded.SelectMany(guarded => signal.Observed.SelectMany(observed => new[] { (guarded, observed), (observed, guarded) }))),
        ];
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
                            .Select(block => new Block(block, block.Any(track => intoPathBlocks.Contains(new TrackEnd(track.Id, 0)) || intoPathBlocks.Contains(new TrackEnd(track.Id, 1)))))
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
