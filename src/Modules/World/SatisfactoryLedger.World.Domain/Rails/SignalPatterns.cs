using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SignalPatterns
{
    private const double AtGradeWithinMetres = 2;

    private const double ClearOfTrackEndsMetres = 0.5;

    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        List<Signal> onTrack = SignalErrors.OnTrack(layout);

        foreach (RailDesignRisk risk in SignalledOneWay(layout, onTrack))
        {
            yield return risk;
        }

        HashSet<BuildableId> atSwitches = [.. layout.Switches.Select(junction => junction.End.Track)];
        List<TrainStation> stations = [.. layout.Networks.SelectMany(network => network.Stations)];
        foreach (Block block in layout.Blocks)
        {
            HashSet<BuildableId> tracks = [.. block.Tracks.Select(track => track.Id)];
            List<Signal> entries = SignalErrors.EntriesOf(onTrack, tracks);
            if (entries.Count == 0)
            {
                continue;
            }

            bool holdsASwitch = tracks.Overlaps(atSwitches);
            int blockSignals = entries.Count(signal => signal.Kind == SignalKind.Block);
            if (holdsASwitch && blockSignals >= 2)
            {
                yield return AtBlock(layout, RailDesignRiskKind.JunctionGuardedByBlockSignals, block, entries[0], [new DesignRiskNumber("entry block signals", Count: blockSignals)]);
            }

            if (block.IsPathBlock && !holdsASwitch && !SignalErrors.HoldsAStation(stations, tracks) && !block.Tracks.Any(track => CrossesAnother(layout, track)))
            {
                yield return AtBlock(layout, RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo, block, entries[0], []);
            }
        }
    }

    internal static List<SignalPoint> PointsOnRuns(List<Signal> onTrack, Dictionary<BuildableId, int> runs) =>
        [
            .. PointsOf(onTrack)
                .Where(point => runs.ContainsKey(point.First.Track) && runs.ContainsKey(point.Second.Track) && runs[point.First.Track] == runs[point.Second.Track] && point.First.Track != point.Second.Track)
                .Select(point => point with { Run = runs[point.First.Track] }),
        ];

    private static IEnumerable<SignalPoint> PointsOf(List<Signal> onTrack) => onTrack
        .Select(signal => (Signal: signal, From: signal.Guarded[0], Into: signal.Observed[0]))
        .GroupBy(point => Ordered(point.From, point.Into))
        .Select(point => new SignalPoint(
            -1,
            point.Key.First,
            point.Key.Second,
            [.. point.Select(signal => (signal.Signal, signal.From, signal.Into))],
            point.Select(signal => signal.From == point.Key.First).Distinct().Count() == 2));

    internal static HashSet<(TrackEnd Leaving, TrackEnd Entering)> PassedFromBehind(List<Signal> onTrack)
    {
        HashSet<Signal> bothWays = [.. PointsOf(onTrack).Where(point => point.BothWays).SelectMany(point => point.Signals).Select(signal => signal.Signal)];
        return
        [
            .. onTrack
                .Where(signal => !bothWays.Contains(signal))
                .SelectMany(signal => signal.Observed.SelectMany(observed => signal.Guarded.Select(guarded => (observed, guarded)))),
        ];
    }

    private static IEnumerable<RailDesignRisk> SignalledOneWay(RailLayout layout, List<Signal> onTrack)
    {
        List<SignalPoint> points = PointsOnRuns(onTrack, RunsBetweenSwitches(layout));
        HashSet<int> twoWay = [.. points.Where(point => point.BothWays).Select(point => point.Run)];
        foreach (SignalPoint point in points.Where(point => !point.BothWays && twoWay.Contains(point.Run)))
        {
            foreach (var lone in point.Signals)
            {
                yield return new RailDesignRisk(
                    RailDesignRiskKind.TwoWayTrackSignalledOneWay,
                    RailRiskSite.Signal,
                    lone.Signal.Id,
                    [lone.From.Track, lone.Into.Track],
                    [],
                    [],
                    layout.FacingOf(lone.Signal)!.At,
                    Unused: false);
            }
        }
    }

    internal static Dictionary<BuildableId, int> RunsBetweenSwitches(RailLayout layout)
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

                foreach (TrackEnd end in new[] { new TrackEnd(track, 0), new TrackEnd(track, 1) }.Where(end => !switchEnds.Contains(end)))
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

    private static (TrackEnd First, TrackEnd Second) Ordered(TrackEnd a, TrackEnd b) =>
        (string.CompareOrdinal(a.Track.Id, b.Track.Id), a.Index.CompareTo(b.Index)) is ( < 0, _) or (0, <= 0) ? (a, b) : (b, a);

    private static bool CrossesAnother(RailLayout layout, Track track)
    {
        IReadOnlyList<PointInMetres> line = track.Polyline();
        List<PointInMetres> ends = [line[0], line[^1]];
        foreach (Track other in layout.Tracks.Where(other => other.Id != track.Id))
        {
            IReadOnlyList<PointInMetres> otherLine = other.Polyline();
            if (!BoxesMeet(line, otherLine))
            {
                continue;
            }

            List<PointInMetres> allEnds = [.. ends, otherLine[0], otherLine[^1]];
            for (int i = 0; i + 1 < line.Count; i++)
            {
                for (int j = 0; j + 1 < otherLine.Count; j++)
                {
                    if (Crossing(line[i], line[i + 1], otherLine[j], otherLine[j + 1]) is { } at
                        && allEnds.All(end => Math.Sqrt(Math.Pow(end.X - at.X, 2) + Math.Pow(end.Y - at.Y, 2)) > ClearOfTrackEndsMetres))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool BoxesMeet(IReadOnlyList<PointInMetres> a, IReadOnlyList<PointInMetres> b) =>
        a.Min(point => point.X) <= b.Max(point => point.X) && b.Min(point => point.X) <= a.Max(point => point.X)
        && a.Min(point => point.Y) <= b.Max(point => point.Y) && b.Min(point => point.Y) <= a.Max(point => point.Y);

    private static PointInMetres? Crossing(PointInMetres a, PointInMetres b, PointInMetres c, PointInMetres d)
    {
        double denominator = ((b.X - a.X) * (d.Y - c.Y)) - ((b.Y - a.Y) * (d.X - c.X));
        if (denominator == 0)
        {
            return null;
        }

        double t = (((c.X - a.X) * (d.Y - c.Y)) - ((c.Y - a.Y) * (d.X - c.X))) / denominator;
        double u = (((c.X - a.X) * (b.Y - a.Y)) - ((c.Y - a.Y) * (b.X - a.X))) / denominator;
        if (t is < 0 or > 1 || u is < 0 or > 1)
        {
            return null;
        }

        double z = a.Z + (t * (b.Z - a.Z));
        double otherZ = c.Z + (u * (d.Z - c.Z));
        return Math.Abs(z - otherZ) <= AtGradeWithinMetres ? new PointInMetres(a.X + (t * (b.X - a.X)), a.Y + (t * (b.Y - a.Y)), z) : null;
    }

    private static RailDesignRisk AtBlock(RailLayout layout, RailDesignRiskKind kind, Block block, Signal first, IReadOnlyList<DesignRiskNumber> numbers) => new(
        kind,
        RailRiskSite.Block,
        first.Id,
        [.. block.Tracks.Select(track => track.Id)],
        [],
        numbers,
        layout.FacingOf(first)!.At,
        Unused: false);

    internal sealed record SignalPoint(int Run, TrackEnd First, TrackEnd Second, IReadOnlyList<(Signal Signal, TrackEnd From, TrackEnd Into)> Signals, bool BothWays);
}
