namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class RailLayout
{
    private readonly Dictionary<BuildableId, Track> byId;

    private readonly IReadOnlyCollection<TrackJoin> joins;

    public RailLayout(IReadOnlyCollection<Track> tracks, IReadOnlyCollection<TrackJoin> joins, IReadOnlyCollection<Signal> signals)
    {
        byId = tracks.ToDictionary(track => track.Id);
        this.joins = joins;
        Tracks = tracks;
        Signals = signals;
        Networks = NetworksOf(tracks, joins, signals);
    }

    public IReadOnlyCollection<Track> Tracks { get; }

    public IReadOnlyCollection<Signal> Signals { get; }

    public IReadOnlyList<RailNetwork> Networks { get; }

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

    private static List<RailNetwork> NetworksOf(IReadOnlyCollection<Track> tracks, IReadOnlyCollection<TrackJoin> joins, IReadOnlyCollection<Signal> signals)
    {
        HashSet<TrackEnd> atSignals = [.. signals.SelectMany(signal => signal.Guarded.Concat(signal.Observed))];
        HashSet<TrackEnd> intoPathBlocks = [.. signals.Where(signal => signal.Kind == SignalKind.Path).SelectMany(signal => signal.Observed)];
        ILookup<BuildableId, BuildableId> joined = Joined(joins);
        ILookup<BuildableId, BuildableId> joinedWithinBlocks = Joined(joins.Where(join => !atSignals.Contains(join.A) && !atSignals.Contains(join.B)));

        return
        [
            .. FloodOf(tracks, joined)
                .Select(network => new RailNetwork(
                    network,
                    [
                        .. FloodOf(network, joinedWithinBlocks)
                            .Select(block => new Block(block, block.Any(track => intoPathBlocks.Contains(new TrackEnd(track.Id, 0)) || intoPathBlocks.Contains(new TrackEnd(track.Id, 1)))))
                            .OrderBy(block => block.Tracks[0].Id.Id, StringComparer.Ordinal),
                    ]))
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
