namespace SatisfactoryLedger.World.Domain.Rails;

internal static class StationRisks
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind = Signalling.PassedFromBehind(Signalling.OnTrack(layout));
        foreach (RailNetwork network in layout.Networks)
        {
            foreach (TrainStation station in network.Stations)
            {
                TrackEnd entry = layout.EntryOf(station);
                HashSet<BuildableId> itsOwn = [station.Track, .. station.Platforms.Select(platform => platform.Track)];
                if (network.Tracks.Any(track => !itsOwn.Contains(track.Id)) && !EndsLeadingTo(layout, fromBehind, entry).Any(entered => !itsOwn.Contains(entered.Track)))
                {
                    yield return AtStation(layout, RailDesignRiskKind.StationReachedOnlyBackwards, station, entry);
                }

                HashSet<TrackEnd> otherEntries = [.. network.Stations.Where(other => other.Track != station.Track).Select(layout.EntryOf)];
                if (otherEntries.Count > 0 && !EndsReachedFrom(layout, fromBehind, entry).Any(otherEntries.Contains))
                {
                    yield return AtStation(layout, RailDesignRiskKind.DeadEndStation, station, entry) with
                    {
                        Trains = [.. layout.Trains.Where(train => IsOneHeaded(train) && layout.TimetableOf(train).Contains(station)).Select(train => train.Name)],
                    };
                }
            }
        }
    }

    internal static IEnumerable<TrackEnd> EndsReachedFrom(RailLayout layout, HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind, TrackEnd start) =>
        Flood(start, entered => layout.JoinedTo(entered.Opposite).Where(into => !fromBehind.Contains((entered.Opposite, into))));

    private static IEnumerable<TrackEnd> EndsLeadingTo(RailLayout layout, HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind, TrackEnd goal) =>
        Flood(goal, entered => layout.JoinedTo(entered).Where(left => !fromBehind.Contains((left, entered))).Select(left => left.Opposite));

    private static IEnumerable<TrackEnd> Flood(TrackEnd start, Func<TrackEnd, IEnumerable<TrackEnd>> stepsFrom)
    {
        HashSet<TrackEnd> seen = [start];
        Queue<TrackEnd> next = new([start]);
        while (next.TryDequeue(out TrackEnd? entered))
        {
            foreach (TrackEnd step in stepsFrom(entered).Where(seen.Add))
            {
                next.Enqueue(step);
                yield return step;
            }
        }
    }

    private static bool IsOneHeaded(Train train) =>
        !train.IsTwoHeaded && train.Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive && !vehicle.FacesBackwards);

    private static RailDesignRisk AtStation(RailLayout layout, RailDesignRiskKind kind, TrainStation station, TrackEnd entry) =>
        RailDesignRisk.Found(kind, RailRiskSite.Station, station.Id, [station.Track, .. station.Platforms.Select(platform => platform.Track)], layout.PlaceOf(entry).At);
}
