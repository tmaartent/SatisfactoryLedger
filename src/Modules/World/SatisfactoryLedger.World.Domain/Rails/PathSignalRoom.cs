using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public static class PathSignalRoom
{
    public static IReadOnlyList<TrainStanding> Of(RailLayout layout, Train train, Route route) => Of(new RouteSteps(layout), train, route);

    internal static IEnumerable<TrainRisk> Risks(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        RouteSteps steps = new(layout);
        foreach ((Train train, Route route) in trains)
        {
            foreach (TrainStanding standing in Of(steps, train, route).Where(standing => standing.RoomMetres < train.LengthMetres))
            {
                yield return new TrainRisk(
                    TrainRiskKind.TooLongAfterPathSignal,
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

    private static List<TrainStanding> Of(RouteSteps routeSteps, Train train, Route route)
    {
        List<TrainStanding> standings = [];
        foreach (Leg leg in route.Legs)
        {
            IReadOnlyList<RouteStep> steps = routeSteps.Along(leg);
            for (int step = 1; step < steps.Count; step++)
            {
                if (routeSteps.PassedInto(steps, step) is not { Kind: SignalKind.Block } signal
                    || !routeSteps.Layout.BlockOf(steps[step - 1].Track).IsPathBlock)
                {
                    continue;
                }

                int last = step;
                while (last + 1 < steps.Count && routeSteps.PassedInto(steps, last + 1) is null)
                {
                    last++;
                }

                List<Track> room = [.. steps.Skip(step).Take(last - step + 1).Select(entry => entry.Track)];
                double roomMetres = room.Sum(track => track.LengthMetres);
                double length = train.LengthMetres;
                standings.Add(new TrainStanding(
                    leg.From,
                    leg.To,
                    signal,
                    signal.StandsAt ?? routeSteps.Layout.PlaceOf(steps[step].Entered).At,
                    room,
                    roomMetres,
                    RouteSteps.Back(steps, last, steps[last].Track.LengthMetres, Math.Min(length, roomMetres)),
                    roomMetres < length ? RouteSteps.Back(steps, step - 1, steps[step - 1].Track.LengthMetres, length - roomMetres) : []));
            }
        }

        return standings;
    }
}
