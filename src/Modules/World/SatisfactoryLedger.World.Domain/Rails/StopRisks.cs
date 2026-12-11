using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class StopRisks
{
    private const double MeasuredWithin = 1;

    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        Dictionary<BuildableId, Track> tracks = layout.Tracks.ToDictionary(track => track.Id);
        foreach ((Train train, Route route) in trains)
        {
            HashSet<TrainStation> checkedStops = [];
            foreach (Leg arriving in route.Legs.Where(leg => checkedStops.Add(leg.To)))
            {
                TrainStation stop = arriving.To;
                IReadOnlyList<BuildableId> stopTracks = stop.Tracks;
                double stationMetres = stopTracks.Where(tracks.ContainsKey).Sum(track => tracks[track].LengthMetres);
                if (train.LengthMetres > stationMetres + MeasuredWithin)
                {
                    yield return AtStop(layout, TrainRiskKind.LongerThanItsPlatforms, [train.Id], arriving, stopTracks) with
                    {
                        Numbers = [new DesignRiskNumber("train length", Metres: train.LengthMetres), new DesignRiskNumber("station length", Metres: stationMetres)],
                    };
                }

                List<BuildableId> heldUp =
                [
                    .. trains
                        .Where(other => other.Train != train && other.Route.Legs.Any(leg => PassesThrough(leg, stop, stopTracks)))
                        .Select(other => other.Train.Id),
                ];
                if (heldUp.Count > 0)
                {
                    yield return AtStop(layout, TrainRiskKind.TrainStationOnAThroughLine, [train.Id, .. heldUp], arriving, stopTracks) with { HeldUp = heldUp };
                }
            }
        }
    }

    private static bool PassesThrough(Leg leg, TrainStation stop, IReadOnlyList<BuildableId> stopTracks) =>
        leg.From != stop && leg.To != stop && leg.Tracks.Any(track => stopTracks.Contains(track.Id));

    private static TrainRisk AtStop(RailLayout layout, TrainRiskKind kind, IReadOnlyList<BuildableId> trains, Leg arriving, IReadOnlyList<BuildableId> stopTracks) => new(
        kind,
        trains,
        arriving.From,
        arriving.To,
        TrainRiskSite.Station,
        arriving.To.Id,
        stopTracks,
        [],
        layout.PlaceOf(layout.EntryOf(arriving.To)).At);
}
