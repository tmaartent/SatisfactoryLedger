using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SignalPatterns
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        foreach (RailDesignRisk risk in SignalledOneWay(layout))
        {
            yield return risk;
        }

        HashSet<BuildableId> atSwitches = [.. layout.Switches.Select(junction => junction.End.Track)];
        foreach (Block block in layout.Blocks)
        {
            HashSet<BuildableId> tracks = [.. block.Tracks.Select(track => track.Id)];
            IReadOnlyList<Signal> entries = layout.EntriesOf(block);
            if (entries.Count == 0)
            {
                continue;
            }

            bool holdsASwitch = tracks.Overlaps(atSwitches);
            int blockSignals = entries.Count(signal => signal.Kind == SignalKind.Block);
            if (holdsASwitch && blockSignals >= 2)
            {
                yield return AtBlock(layout, RailDesignRiskKind.JunctionGuardedByBlockSignals, block, entries[0], [DesignRiskNumber.Counted(blockSignals, "entry block signal", "entry block signals")]) with
                {
                    Signals = [.. entries.Where(signal => signal.Kind == SignalKind.Block).Select(signal => signal.Id)],
                };
            }

            if (block.IsPathBlock && !holdsASwitch && !layout.HoldsAStation(block) && !block.Tracks.Any(track => CrossesAnother(layout, track)))
            {
                yield return AtBlock(layout, RailDesignRiskKind.PathSignalWhereABlockSignalWouldDo, block, entries[0]) with
                {
                    Signals = [.. entries.Select(signal => signal.Id)],
                };
            }
        }
    }

    private static IEnumerable<RailDesignRisk> SignalledOneWay(RailLayout layout)
    {
        foreach (RunOfTrack run in layout.Runs.Where(run => run.Points.Any(point => point.BothWays)))
        {
            foreach (var lone in run.Points.Where(point => !point.BothWays).SelectMany(point => point.Signals))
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
        return layout.Tracks.Any(other => other.Id != track.Id && TrackCrossings.Cross(line, other.Polyline()));
    }

    private static RailDesignRisk AtBlock(RailLayout layout, RailDesignRiskKind kind, Block block, Signal first, IReadOnlyList<DesignRiskNumber>? numbers = null) =>
        RailDesignRisk.Found(kind, RailRiskSite.Block, first.Id, [.. block.Tracks.Select(track => track.Id)], layout.FacingOf(first)!.At, numbers);
}
