using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SignalErrors
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        HashSet<BuildableId> known = [.. layout.Tracks.Select(track => track.Id)];
        List<Signal> onTrack = OnTrack(layout);
        foreach (Signal signal in layout.Signals.Except(onTrack).OrderBy(signal => signal.Id.Id, StringComparer.Ordinal))
        {
            if (layout.FacingOf(signal) is { } facing)
            {
                yield return new RailDesignRisk(
                    RailDesignRiskKind.SignalOnNoTrack,
                    RailRiskSite.Signal,
                    signal.Id,
                    [.. signal.Guarded.Concat(signal.Observed).Select(end => end.Track).Where(known.Contains).Distinct()],
                    [signal.Id],
                    [],
                    facing.At,
                    Unused: false);
            }
        }

        HashSet<TrackEnd> closed = [.. layout.BufferStops.Select(stop => stop.End)];
        List<TrainStation> stations = [.. layout.Networks.SelectMany(network => network.Stations)];
        foreach (Block block in layout.Blocks)
        {
            HashSet<BuildableId> tracks = [.. block.Tracks.Select(track => track.Id)];
            List<Signal> entries = EntriesOf(onTrack, tracks);
            if (entries.Count == 0)
            {
                continue;
            }

            if (!onTrack.Any(signal => signal.Guarded.Any(end => tracks.Contains(end.Track))) && !IsTerminus(layout, block, closed))
            {
                yield return InError(layout, RailDesignRiskKind.NoExitSignal, block, entries);
            }

            if (entries.Any(signal => LoopsIntoItself(layout, signal)))
            {
                yield return InError(layout, RailDesignRiskKind.SignalLoopsIntoItself, block, entries);
            }

            int pathSignals = entries.Count(signal => signal.Kind == SignalKind.Path);
            if (pathSignals > 0 && pathSignals < entries.Count)
            {
                yield return InError(
                    layout,
                    RailDesignRiskKind.MixedEntrySignals,
                    block,
                    entries,
                    [new DesignRiskNumber("block signals", Count: entries.Count - pathSignals), new DesignRiskNumber("path signals", Count: pathSignals)]);
            }

            if (block.IsPathBlock && HoldsAStation(stations, tracks))
            {
                yield return InError(layout, RailDesignRiskKind.StationInAPathBlock, block, entries);
            }
        }
    }

    internal static List<Signal> OnTrack(RailLayout layout)
    {
        HashSet<BuildableId> known = [.. layout.Tracks.Select(track => track.Id)];
        return
        [
            .. layout.Signals
                .Where(signal => signal.Guarded.Any(end => known.Contains(end.Track)) && signal.Observed.Any(end => known.Contains(end.Track)))
                .OrderBy(signal => signal.Id.Id, StringComparer.Ordinal),
        ];
    }

    internal static List<Signal> EntriesOf(List<Signal> onTrack, HashSet<BuildableId> blockTracks) =>
        [.. onTrack.Where(signal => signal.Observed.Any(end => blockTracks.Contains(end.Track)))];

    internal static bool HoldsAStation(List<TrainStation> stations, HashSet<BuildableId> blockTracks) =>
        stations.Any(station => blockTracks.Contains(station.Track) || station.Platforms.Any(platform => blockTracks.Contains(platform.Track)));

    private static bool IsTerminus(RailLayout layout, Block block, HashSet<TrackEnd> closed)
    {
        List<TrackEnd> open = [.. block.Tracks.SelectMany(track => new[] { new TrackEnd(track.Id, 0), new TrackEnd(track.Id, 1) }).Where(end => !layout.IsJoined(end))];
        return open.Count > 0 && open.All(closed.Contains);
    }

    private static bool LoopsIntoItself(RailLayout layout, Signal signal)
    {
        HashSet<TrackEnd> behind = [.. signal.Guarded];
        HashSet<TrackEnd> entered = [];
        Queue<TrackEnd> next = new(signal.Observed);
        while (next.TryDequeue(out TrackEnd? into))
        {
            if (!entered.Add(into))
            {
                continue;
            }

            TrackEnd leaving = into with { Index = 1 - into.Index };
            if (behind.Contains(leaving))
            {
                return true;
            }

            foreach (TrackEnd joined in layout.JoinedWithinItsBlock(leaving))
            {
                next.Enqueue(joined);
            }
        }

        return false;
    }

    private static RailDesignRisk InError(RailLayout layout, RailDesignRiskKind kind, Block block, List<Signal> entries, IReadOnlyList<DesignRiskNumber>? numbers = null) => new(
        kind,
        RailRiskSite.Block,
        entries[0].Id,
        [.. block.Tracks.Select(track => track.Id)],
        [.. entries.Select(signal => signal.Id)],
        numbers ?? [],
        layout.FacingOf(entries[0])!.At,
        Unused: false);
}
