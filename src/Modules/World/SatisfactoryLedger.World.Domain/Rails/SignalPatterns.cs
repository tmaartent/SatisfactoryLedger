using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SignalPatterns
{
    private const double AtGradeWithinMetres = 2;

    private const double ClearOfTrackEndsMetres = 0.5;

    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        List<Signal> onTrack = Signalling.OnTrack(layout);

        foreach (RailDesignRisk risk in SignalledOneWay(layout, onTrack))
        {
            yield return risk;
        }

        HashSet<BuildableId> atSwitches = [.. layout.Switches.Select(junction => junction.End.Track)];
        List<TrainStation> stations = [.. layout.Networks.SelectMany(network => network.Stations)];
        foreach (Block block in layout.Blocks)
        {
            HashSet<BuildableId> tracks = [.. block.Tracks.Select(track => track.Id)];
            List<Signal> entries = Signalling.EntriesOf(onTrack, tracks);
            if (entries.Count == 0)
            {
                continue;
            }

            bool holdsASwitch = tracks.Overlaps(atSwitches);
            int blockSignals = entries.Count(signal => signal.Kind == SignalKind.Block);
            if (holdsASwitch && blockSignals >= 2)
            {
                yield return AtBlock(layout, RailDesignRiskKind.JunctionGuardedByBlockSignals, block, entries[0], [new DesignRiskNumber("entry block signals", Count: blockSignals)]) with
                {
                    Signals = [.. entries.Where(signal => signal.Kind == SignalKind.Block).Select(signal => signal.Id)],
                };
            }

            if (block.IsPathBlock && !holdsASwitch && !Signalling.HoldsAStation(stations, tracks) && !block.Tracks.Any(track => CrossesAnother(layout, track)))
            {
                yield return AtBlock(layout, RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo, block, entries[0]) with
                {
                    Signals = [.. entries.Select(signal => signal.Id)],
                };
            }
        }
    }

    private static IEnumerable<RailDesignRisk> SignalledOneWay(RailLayout layout, List<Signal> onTrack)
    {
        foreach (IGrouping<int, SignalPoint> run in Signalling.PointsOnRuns(onTrack, Signalling.RunsBetweenSwitches(layout)).Where(run => run.Any(point => point.BothWays)))
        {
            foreach (var lone in run.Where(point => !point.BothWays).SelectMany(point => point.Signals))
            {
                yield return RailDesignRisk.Found(
                    RailDesignRiskKind.TwoWayTrackSignalledOneWay,
                    RailRiskSite.Signal,
                    lone.Signal.Id,
                    [lone.From.Track, lone.Into.Track],
                    layout.FacingOf(lone.Signal)!.At);
            }
        }
    }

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
                        && allEnds.All(end => end.DistanceOnTheMapTo(at) > ClearOfTrackEndsMetres))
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

    private static RailDesignRisk AtBlock(RailLayout layout, RailDesignRiskKind kind, Block block, Signal first, IReadOnlyList<DesignRiskNumber>? numbers = null) =>
        RailDesignRisk.Found(kind, RailRiskSite.Block, first.Id, [.. block.Tracks.Select(track => track.Id)], layout.FacingOf(first)!.At, numbers);
}
