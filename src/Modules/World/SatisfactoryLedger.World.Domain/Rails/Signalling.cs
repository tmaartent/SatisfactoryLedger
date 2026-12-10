namespace SatisfactoryLedger.World.Domain.Rails;

internal static class Signalling
{
    public static List<Signal> OnTrack(RailLayout layout)
    {
        HashSet<BuildableId> known = [.. layout.Tracks.Select(track => track.Id)];
        return
        [
            .. layout.Signals
                .Where(signal => signal.Guarded.Any(end => known.Contains(end.Track)) && signal.Observed.Any(end => known.Contains(end.Track)))
                .OrderBy(signal => signal.Id.Id, StringComparer.Ordinal),
        ];
    }

    public static List<Signal> EntriesOf(List<Signal> onTrack, HashSet<BuildableId> blockTracks) =>
        [.. onTrack.Where(signal => signal.Observed.Any(end => blockTracks.Contains(end.Track)))];

    public static bool HoldsAStation(List<TrainStation> stations, HashSet<BuildableId> blockTracks) =>
        stations.Any(station => blockTracks.Contains(station.Track) || station.Platforms.Any(platform => blockTracks.Contains(platform.Track)));

    public static HashSet<(TrackEnd Leaving, TrackEnd Entering)> PassedFromBehind(List<Signal> onTrack)
    {
        HashSet<Signal> bothWays = [.. PointsOf(onTrack).Where(point => point.BothWays).SelectMany(point => point.Signals).Select(signal => signal.Signal)];
        return
        [
            .. onTrack
                .Where(signal => !bothWays.Contains(signal))
                .SelectMany(signal => signal.Observed.SelectMany(observed => signal.Guarded.Select(guarded => (observed, guarded)))),
        ];
    }

    public static Dictionary<BuildableId, int> RunsBetweenSwitches(RailLayout layout)
    {
        HashSet<TrackEnd> switchEnds = [.. layout.Switches.Select(junction => junction.End)];
        Dictionary<BuildableId, int> runOf = [];
        foreach (Track start in layout.Tracks)
        {
            if (runOf.ContainsKey(start.Id))
            {
                continue;
            }

            int run = runOf.Count;
            Stack<BuildableId> next = new([start.Id]);
            while (next.TryPop(out BuildableId? track))
            {
                if (!runOf.TryAdd(track, run))
                {
                    continue;
                }

                foreach (TrackEnd end in TrackEnd.BothOf(track).Where(end => !switchEnds.Contains(end)))
                {
                    foreach (TrackEnd joined in layout.JoinedTo(end).Where(joined => !switchEnds.Contains(joined)))
                    {
                        next.Push(joined.Track);
                    }
                }
            }
        }

        return runOf;
    }

    public static ILookup<int, SignalPoint> PointsOnRuns(List<Signal> onTrack, Dictionary<BuildableId, int> runs) => PointsOf(onTrack)
        .Where(point => point.First.Track != point.Second.Track && runs.ContainsKey(point.First.Track) && runs.ContainsKey(point.Second.Track) && runs[point.First.Track] == runs[point.Second.Track])
        .ToLookup(point => runs[point.First.Track]);

    public static List<Signal> EntriesOfRun(RailLayout layout, List<Signal> onTrack, HashSet<BuildableId> run)
    {
        HashSet<TrackEnd> switchEnds = [.. layout.Switches.Select(junction => junction.End)];
        IEnumerable<TrackEnd> AlongTheRun(TrackEnd end) =>
            switchEnds.Contains(end) ? [] : layout.JoinedTo(end).Where(joined => run.Contains(joined.Track) && !switchEnds.Contains(joined));
        HashSet<Signal> entries = [];
        HashSet<TrackEnd> entered = [];
        Queue<TrackEnd> next = new(run.SelectMany(TrackEnd.BothOf).Where(end => !AlongTheRun(end).Any()));
        while (next.TryDequeue(out TrackEnd? into))
        {
            if (!entered.Add(into))
            {
                continue;
            }

            List<Signal> facingIn = [.. onTrack.Where(signal => signal.Observed.Contains(into))];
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

    private static IEnumerable<SignalPoint> PointsOf(List<Signal> onTrack) => onTrack
        .Select(signal => (Signal: signal, From: signal.Guarded[0], Into: signal.Observed[0]))
        .GroupBy(point => Ordered(point.From, point.Into))
        .Select(point => new SignalPoint(
            point.Key.First,
            point.Key.Second,
            [.. point.Select(signal => (signal.Signal, signal.From, signal.Into))],
            point.Select(signal => signal.From == point.Key.First).Distinct().Count() == 2));

    private static (TrackEnd First, TrackEnd Second) Ordered(TrackEnd a, TrackEnd b) =>
        (string.CompareOrdinal(a.Track.Id, b.Track.Id), a.Index.CompareTo(b.Index)) is ( < 0, _) or (0, <= 0) ? (a, b) : (b, a);
}
