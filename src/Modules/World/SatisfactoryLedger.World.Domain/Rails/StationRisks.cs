using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class StationRisks
{
    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        foreach (RailNetwork network in layout.Networks)
        {
            foreach (TrainStation station in network.Stations)
            {
                TrackEnd entry = layout.EntryOf(station);
                HashSet<BuildableId> itsOwn = [.. station.Tracks];
                if (network.Tracks.Any(track => !itsOwn.Contains(track.Id)) && !EndsLeadingTo(layout, entry).Any(entered => !itsOwn.Contains(entered.Track)))
                {
                    yield return AtStation(layout, RailDesignRiskKind.StationReachedOnlyBackwards, station, entry);
                }

                HashSet<TrackEnd> otherEntries = [.. network.Stations.Where(other => other.Track != station.Track).Select(layout.EntryOf)];
                if (otherEntries.Count > 0 && !EndsReachedFrom(layout, entry).Any(otherEntries.Contains))
                {
                    yield return AtStation(layout, RailDesignRiskKind.DeadEndStation, station, entry) with
                    {
                        Trains = [.. layout.Trains.Where(train => IsOneHeaded(train) && layout.TimetableOf(train).Contains(station)).Select(train => train.Name)],
                    };
                }
            }
        }
    }

    private static IEnumerable<TrackEnd> EndsReachedFrom(RailLayout layout, TrackEnd start) =>
        Flood(start, entered => layout.JoinedTo(entered.Opposite).Where(into => layout.MayPass(entered.Opposite, into)));

    private static IEnumerable<TrackEnd> EndsLeadingTo(RailLayout layout, TrackEnd goal) =>
        Flood(goal, entered => layout.JoinedTo(entered).Where(left => layout.MayPass(left, entered)).Select(left => left.Opposite));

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
        !train.IsTwoHeaded && train.Cars.Any(car => car.Kind == CarKind.Locomotive && !car.FacesBackwards);

    private static RailDesignRisk AtStation(RailLayout layout, RailDesignRiskKind kind, TrainStation station, TrackEnd entry) =>
        RailDesignRisk.Found(kind, RailRiskSite.Station, station.Id, station.Tracks, layout.PlaceOf(entry).At) with { NearestStation = new NearestStation(station.Name, 0) };
}
