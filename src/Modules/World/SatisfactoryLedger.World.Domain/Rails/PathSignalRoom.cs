using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public static class PathSignalRoom
{
    public static IReadOnlyList<TrainStanding> Of(RailLayout layout, Train train, Route route) =>
        TrainErrors.CanDriveItself(train) ? Of(layout, new RouteSteps(layout), train, route) : [];

    internal static IEnumerable<TrainRisk> Risks(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        RouteSteps steps = new(layout);
        foreach ((Train train, Route route) in trains)
        {
            foreach (TrainStanding standing in Of(layout, steps, train, route).Where(standing => standing.RoomMetres < train.LengthMetres))
            {
                yield return new TrainRisk(
                    TrainRiskKind.DoesNotFitAfterPathSignal,
                    [train.Id],
                    standing.From,
                    standing.To,
                    TrainRiskSite.Signal,
                    standing.Signal.Id,
                    [.. standing.Room.Select(track => track.Id)],
                    [new DesignRiskNumber("train length", Metres: train.LengthMetres), new DesignRiskNumber("room", Metres: standing.RoomMetres)],
                    standing.Place);
            }
        }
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

                double length = train.LengthMetres;
                standings.Add(new TrainStanding(
                    leg.From,
                    leg.To,
                    room.Signal,
                    room.Place,
                    room.Tracks,
                    room.Metres,
                    RouteSteps.Back(steps, room.LastStep, Math.Min(length, room.Metres)),
                    room.Metres < length ? RouteSteps.Back(steps, step - 1, length - room.Metres) : []));
            }
        }

        return standings;
    }
}
