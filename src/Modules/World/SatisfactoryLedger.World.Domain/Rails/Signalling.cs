namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed class Signalling
{
    private readonly RailLayout layout;

    private readonly HashSet<(TrackEnd Leaving, TrackEnd Entering)> passedFromBehind;

    private readonly Dictionary<BuildableId, RunOfTrack> runOf;

    private readonly ILookup<Block, Signal> entriesOf;

    private readonly HashSet<Block> holdingAStation;

    private readonly HashSet<TrackEnd> switchEnds;

    public Signalling(RailLayout layout)
    {
        this.layout = layout;
        Dictionary<BuildableId, Track> tracks = layout.Tracks.ToDictionary(track => track.Id);
        OnTrack =
        [
            .. layout.Signals
                .Where(signal => signal.Guarded.Any(end => tracks.ContainsKey(end.Track)) && signal.Observed.Any(end => tracks.ContainsKey(end.Track)))
                .OrderBy(signal => signal.Id.Id, StringComparer.Ordinal),
        ];
        switchEnds = [.. layout.Switches.Select(junction => junction.End)];
        List<SignalPoint> points = [.. PointsOf(OnTrack)];
        HashSet<Signal> bothWays = [.. points.Where(point => point.BothWays).SelectMany(point => point.Signals).Select(signal => signal.Signal)];
        passedFromBehind =
        [
            .. OnTrack
                .Where(signal => !bothWays.Contains(signal))
                .SelectMany(signal => signal.Observed.SelectMany(observed => signal.Guarded.Select(guarded => (observed, guarded)))),
        ];
        List<List<BuildableId>> runs = RunsBetweenSwitches();
        Dictionary<BuildableId, int> placeOf = runs
            .SelectMany((run, place) => run.Select(track => (Id: track, Place: place)))
            .ToDictionary(entry => entry.Id, entry => entry.Place);
        ILookup<int, SignalPoint> pointsOn = points
            .Where(point => point.First.Track != point.Second.Track && placeOf.ContainsKey(point.First.Track) && placeOf.ContainsKey(point.Second.Track) && placeOf[point.First.Track] == placeOf[point.Second.Track])
            .ToLookup(point => placeOf[point.First.Track]);
        Runs = [.. runs.Select((run, place) => new RunOfTrack([.. run.Where(tracks.ContainsKey).Select(track => tracks[track])], [.. pointsOn[place]]))];
        runOf = Runs.SelectMany(run => run.Tracks.Select(track => (track.Id, Run: run))).ToDictionary(entry => entry.Id, entry => entry.Run);
        entriesOf = OnTrack
            .SelectMany(signal => signal.Observed.Where(end => tracks.ContainsKey(end.Track)).Select(end => (Block: layout.BlockOf(tracks[end.Track]), Signal: signal)))
            .Distinct()
            .ToLookup(entry => entry.Block, entry => entry.Signal);
        holdingAStation =
        [
            .. layout.Networks
                .SelectMany(network => network.Stations)
                .SelectMany(station => station.Tracks)
                .Where(tracks.ContainsKey)
                .Select(track => layout.BlockOf(tracks[track])),
        ];
    }

    public IReadOnlyList<Signal> OnTrack { get; }

    public IReadOnlyList<RunOfTrack> Runs { get; }

    public RunOfTrack RunOf(Track track) => runOf[track.Id];

    public IReadOnlyList<Signal> EntriesOf(Block block) => [.. entriesOf[block]];

    public bool HoldsAStation(Block block) => holdingAStation.Contains(block);

    public bool MayPass(TrackEnd leaving, TrackEnd entering) => !passedFromBehind.Contains((leaving, entering));

    public IReadOnlyList<Signal> EntriesOf(RunOfTrack run)
    {
        HashSet<BuildableId> along = [.. run.Tracks.Select(track => track.Id)];
        IEnumerable<TrackEnd> AlongTheRun(TrackEnd end) =>
            switchEnds.Contains(end) ? [] : layout.JoinedTo(end).Where(joined => along.Contains(joined.Track) && !switchEnds.Contains(joined));
        HashSet<Signal> entries = [];
        HashSet<TrackEnd> entered = [];
        Queue<TrackEnd> next = new(along.SelectMany(TrackEnd.BothOf).Where(end => !AlongTheRun(end).Any()));
        while (next.TryDequeue(out TrackEnd? into))
        {
            if (!entered.Add(into))
            {
                continue;
            }

            List<Signal> facingIn = [.. OnTrack.Where(signal => signal.Observed.Contains(into))];
            if (facingIn.Count > 0)
            {
                entries.UnionWith(facingIn);
                continue;
            }

            foreach (TrackEnd joined in AlongTheRun(into.Opposite))
            {
                next.Enqueue(joined);
            }
        }

        return [.. entries];
    }

    private static IEnumerable<SignalPoint> PointsOf(IReadOnlyList<Signal> onTrack) => onTrack
        .Select(signal => (Signal: signal, From: signal.Guarded[0], Into: signal.Observed[0]))
        .GroupBy(point => Ordered(point.From, point.Into))
        .Select(point => new SignalPoint(
            point.Key.First,
            point.Key.Second,
            [.. point.Select(signal => (signal.Signal, signal.From, signal.Into))],
            point.Select(signal => signal.From == point.Key.First).Distinct().Count() == 2));

    private static (TrackEnd First, TrackEnd Second) Ordered(TrackEnd a, TrackEnd b) =>
        (string.CompareOrdinal(a.Track.Id, b.Track.Id), a.Index.CompareTo(b.Index)) is ( < 0, _) or (0, <= 0) ? (a, b) : (b, a);

    private List<List<BuildableId>> RunsBetweenSwitches()
    {
        HashSet<BuildableId> placed = [];
        List<List<BuildableId>> runs = [];
        foreach (Track start in layout.Tracks.Where(track => !placed.Contains(track.Id)))
        {
            List<BuildableId> run = [];
            Stack<BuildableId> next = new([start.Id]);
            while (next.TryPop(out BuildableId? track))
            {
                if (!placed.Add(track))
                {
                    continue;
                }

                run.Add(track);
                foreach (TrackEnd end in TrackEnd.BothOf(track).Where(end => !switchEnds.Contains(end)))
                {
                    foreach (TrackEnd joined in layout.JoinedTo(end).Where(joined => !switchEnds.Contains(joined)))
                    {
                        next.Push(joined.Track);
                    }
                }
            }

            runs.Add(run);
        }

        return runs;
    }
}
