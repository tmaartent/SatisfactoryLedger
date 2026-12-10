namespace SatisfactoryLedger.World.Domain.Rails;

internal static class TrainErrors
{
    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind = Signalling.PassedFromBehind(Signalling.OnTrack(layout));
        HashSet<TrainStation> onTrack = [.. layout.Networks.SelectMany(network => network.Stations)];
        foreach ((Train train, Route route) in trains)
        {
            if (!CanDriveItself(train))
            {
                yield return new TrainRisk(TrainRiskKind.InvalidLocomotivePlacement, [train.Id], null, null, TrainRiskSite.Train, train.Id, [], [], null);
                continue;
            }

            foreach (UnpredictableLeg leg in route.Unpredictable.Where(leg => leg.Why == LegProblem.NoWay))
            {
                yield return AtStop(layout, onTrack, TrainRiskKind.NoPath, train, leg.From!, leg.To!);
            }

            IEnumerable<(TrainStation From, TrainStation To)> reachedIgnoringSignals = route.Legs
                .Select(leg => (leg.From, leg.To))
                .Concat(route.Unpredictable.Where(leg => leg.Why == LegProblem.EqualRoutes).Select(leg => (leg.From!, leg.To!)));
            foreach ((TrainStation from, TrainStation to) in reachedIgnoringSignals.Where(leg => !Reaches(layout, fromBehind, train, leg.From, leg.To)))
            {
                yield return AtStop(layout, onTrack, TrainRiskKind.StationUnreachableWithSignals, train, from, to);
            }
        }
    }

    private static bool CanDriveItself(Train train) =>
        train.Vehicles is [{ Kind: VehicleKind.Locomotive, FacesBackwards: false }, ..] or [.., { Kind: VehicleKind.Locomotive, FacesBackwards: true }];

    private static bool Reaches(RailLayout layout, HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind, Train train, TrainStation from, TrainStation to)
    {
        TrackEnd docked = layout.EntryOf(from);
        TrackEnd goal = layout.EntryOf(to);
        IEnumerable<TrackEnd> behind = train.IsTwoHeaded
            ? layout.JoinedTo(docked).Where(into => !fromBehind.Contains((docked, into)))
            : [];
        return StationRisks.EndsReachedFrom(layout, fromBehind, docked).Contains(goal)
            || behind.Any(into => into == goal || StationRisks.EndsReachedFrom(layout, fromBehind, into).Contains(goal));
    }

    private static TrainRisk AtStop(RailLayout layout, HashSet<TrainStation> onTrack, TrainRiskKind kind, Train train, TrainStation from, TrainStation to) => new(
        kind,
        [train.Id],
        from,
        to,
        TrainRiskSite.Station,
        to.Id,
        [to.Track, .. to.Platforms.Select(platform => platform.Track)],
        [],
        onTrack.Contains(to) ? layout.PlaceOf(layout.EntryOf(to)).At : null);
}
