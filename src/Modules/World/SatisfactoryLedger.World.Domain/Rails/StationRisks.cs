namespace SatisfactoryLedger.World.Domain.Rails;

internal static class StationRisks
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind =
        [
            .. layout.Signals
                .Where(signal => !signal.IsTwoWay)
                .SelectMany(signal => signal.Observed.SelectMany(observed => signal.Guarded.Select(guarded => (observed, guarded)))),
        ];
        foreach (RailNetwork network in layout.Networks)
        {
            foreach (TrainStation station in network.Stations)
            {
                TrackEnd entry = layout.EntryOf(station);
                if (network.Tracks.Count > 1 && !Walk(layout, fromBehind, entry, backwards: true).Any(entered => entered.Track != station.Track))
                {
                    yield return AtStation(layout, RailDesignRiskKind.StationReachedOnlyBackwards, station, entry);
                }

                HashSet<TrackEnd> otherEntries = [.. network.Stations.Where(other => other.Track != station.Track).Select(layout.EntryOf)];
                if (otherEntries.Count > 0 && !Walk(layout, fromBehind, entry, backwards: false).Any(otherEntries.Contains))
                {
                    yield return AtStation(layout, RailDesignRiskKind.DeadEndStation, station, entry) with
                    {
                        Trains = [.. layout.Trains.Where(train => IsOneHeaded(train) && layout.TimetableOf(train).Contains(station)).Select(train => train.Name)],
                    };
                }
            }
        }
    }

    private static IEnumerable<TrackEnd> Walk(RailLayout layout, HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind, TrackEnd start, bool backwards)
    {
        HashSet<TrackEnd> seen = [start];
        Queue<TrackEnd> next = new([start]);
        while (next.TryDequeue(out TrackEnd? entered))
        {
            TrackEnd leaving = entered with { Index = 1 - entered.Index };
            IEnumerable<TrackEnd> steps = backwards
                ? layout.JoinedTo(entered).Where(left => !fromBehind.Contains((left, entered))).Select(left => left with { Index = 1 - left.Index })
                : layout.JoinedTo(leaving).Where(into => !fromBehind.Contains((leaving, into)));
            foreach (TrackEnd step in steps.Where(seen.Add))
            {
                next.Enqueue(step);
                yield return step;
            }
        }
    }

    private static bool IsOneHeaded(Train train) =>
        !train.IsTwoHeaded && train.Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive && !vehicle.FacesBackwards);

    private static RailDesignRisk AtStation(RailLayout layout, RailDesignRiskKind kind, TrainStation station, TrackEnd entry) => new(
        kind,
        RailRiskSite.Station,
        station.Id,
        [station.Track, .. station.Platforms.Select(platform => platform.Track)],
        [],
        [],
        layout.PlaceOf(entry).At,
        Unused: false);
}
