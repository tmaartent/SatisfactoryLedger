using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SignalErrors
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        HashSet<BuildableId> known = [.. layout.Tracks.Select(track => track.Id)];
        List<Signal> onTrack = Signalling.OnTrack(layout);
        foreach (Signal signal in layout.Signals.Except(onTrack).OrderBy(signal => signal.Id.Id, StringComparer.Ordinal))
        {
            yield return RailDesignRisk.Found(
                RailDesignRiskKind.SignalOnNoTrack,
                RailRiskSite.Signal,
                signal.Id,
                [.. signal.Guarded.Concat(signal.Observed).Select(end => end.Track).Where(known.Contains).Distinct()],
                layout.FacingOf(signal)?.At ?? signal.StandsAt,
                signalsInError: [signal.Id]);
        }

        HashSet<TrackEnd> closed = [.. layout.BufferStops.Select(stop => stop.End)];
        List<TrainStation> stations = [.. layout.Networks.SelectMany(network => network.Stations)];
        foreach (Block block in layout.Blocks)
        {
            HashSet<BuildableId> tracks = [.. block.Tracks.Select(track => track.Id)];
            List<Signal> entries = Signalling.EntriesOf(onTrack, tracks);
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

            if (block.IsPathBlock && Signalling.HoldsAStation(stations, tracks))
            {
                yield return InError(layout, RailDesignRiskKind.StationInAPathBlock, block, entries);
            }
        }
    }

    private static bool IsTerminus(RailLayout layout, Block block, HashSet<TrackEnd> closed)
    {
        List<TrackEnd> open = [.. block.Tracks.SelectMany(track => TrackEnd.BothOf(track.Id)).Where(end => !layout.IsJoined(end))];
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

            if (behind.Contains(into.Opposite))
            {
                return true;
            }

            foreach (TrackEnd joined in layout.JoinedWithinItsBlock(into.Opposite))
            {
                next.Enqueue(joined);
            }
        }

        return false;
    }

    private static RailDesignRisk InError(RailLayout layout, RailDesignRiskKind kind, Block block, List<Signal> entries, IReadOnlyList<DesignRiskNumber>? numbers = null) =>
        RailDesignRisk.Found(
            kind,
            RailRiskSite.Block,
            entries[0].Id,
            [.. block.Tracks.Select(track => track.Id)],
            layout.FacingOf(entries[0])!.At,
            numbers,
            signalsInError: [.. entries.Select(signal => signal.Id)]);
}
