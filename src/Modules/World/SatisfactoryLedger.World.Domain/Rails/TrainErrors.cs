namespace SatisfactoryLedger.World.Domain.Rails;

internal static class TrainErrors
{
    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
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

            foreach (Leg leg in route.Legs.Where(leg => leg.Problem == LegProblem.StationUnreachableWithSignals))
            {
                yield return AtStop(layout, onTrack, TrainRiskKind.StationUnreachableWithSignals, train, leg.From, leg.To);
            }
        }
    }

    internal static bool CanDriveItself(Train train) =>
        train.Cars is [{ Kind: CarKind.Locomotive, FacesBackwards: false }, ..] or [.., { Kind: CarKind.Locomotive, FacesBackwards: true }];

    private static TrainRisk AtStop(RailLayout layout, HashSet<TrainStation> onTrack, TrainRiskKind kind, Train train, TrainStation from, TrainStation to) => new(
        kind,
        [train.Id],
        from,
        to,
        TrainRiskSite.Station,
        to.Id,
        to.Tracks,
        [],
        onTrack.Contains(to) ? layout.PlaceOf(layout.EntryOf(to)).At : null);
}
