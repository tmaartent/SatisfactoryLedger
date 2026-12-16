namespace SatisfactoryLedger.World.Domain.Rails;

internal static class PathSignalRoom
{
    internal static IEnumerable<TrainRisk> Risks(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        RouteSteps steps = new(layout);
        JunctionTraffic traffic = new(layout, trains);
        return TrainStanding.RisksOf(
            TrainRiskKind.DoesNotFitAfterPathSignal,
            trains.SelectMany(routed => Of(layout, steps, routed.Train, routed.Route)
                .Where(standing => !routed.Train.FitsIn(standing.RoomMetres) && traffic.HeldUpBy(routed.Train, standing))
                .Select(standing => (routed.Train, standing))));
    }

    private static List<TrainStanding> Of(RailLayout layout, RouteSteps routeSteps, Train train, Route route)
    {
        List<TrainStanding> standings = [];
        foreach (Leg leg in route.Legs)
        {
            IReadOnlyList<RouteStep> steps = routeSteps.Along(leg);
            for (int step = 1; step < steps.Count; step++)
            {
                if (routeSteps.RoomAfter(steps, step) is not { Signal.Kind: SignalKind.Block } room
                    || !layout.BlockOf(steps[step - 1].Track).IsPathBlock)
                {
                    continue;
                }
                standings.Add(RouteSteps.StandingIn(leg, steps, room, train));
            }
        }

        return standings;
    }
}
