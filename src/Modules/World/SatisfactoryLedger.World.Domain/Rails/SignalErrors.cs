using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SignalErrors
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        HashSet<BuildableId> known = [.. layout.Tracks.Select(track => track.Id)];
        foreach (Signal signal in layout.Signals.Except(layout.SignalsOnTrack).OrderBy(signal => signal.Id.Id, StringComparer.Ordinal))
        {
            yield return RailDesignRisk.Found(
                RailDesignRiskKind.SignalOnNoTrack,
                RailRiskSite.Signal,
                signal.Id,
                [.. signal.Guarded.Concat(signal.Observed).Select(end => end.Track).Where(known.Contains).Distinct()],
                layout.FacingOf(signal)?.At ?? signal.StandsAt,
                signalsInError: [signal.Id]);
        }

        foreach (Block block in layout.Blocks)
        {
            HashSet<BuildableId> tracks = [.. block.Tracks.Select(track => track.Id)];
            IReadOnlyList<Signal> entries = layout.EntriesOf(block);
            if (entries.Count == 0)
            {
                continue;
            }

            if (!layout.SignalsOnTrack.Any(signal => LeadsOutOf(signal, tracks)))
            {
                yield return InError(layout, RailDesignRiskKind.NoExitSignal, block, entries);
            }

            if (entries.Any(signal => LeadsOutOf(signal, tracks) || LoopsIntoItself(layout, signal)))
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
                    [DesignRiskNumber.Counted(entries.Count - pathSignals, "block signal", "block signals"), DesignRiskNumber.Counted(pathSignals, "path signal", "path signals")]);
            }

            if (block.IsPathBlock && layout.HoldsAStation(block))
            {
                yield return InError(layout, RailDesignRiskKind.StationInAPathBlock, block, entries);
            }
        }
    }

    private static bool LeadsOutOf(Signal signal, HashSet<BuildableId> tracks) => signal.Guarded.Any(end => tracks.Contains(end.Track));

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

    private static RailDesignRisk InError(RailLayout layout, RailDesignRiskKind kind, Block block, IReadOnlyList<Signal> entries, IReadOnlyList<DesignRiskNumber>? numbers = null) =>
        RailDesignRisk.Found(
            kind,
            RailRiskSite.Block,
            entries[0].Id,
            [.. block.Tracks.Select(track => track.Id)],
            layout.FacingOf(entries[0])!.At,
            numbers,
            signalsInError: [.. entries.Select(signal => signal.Id)]);
}
