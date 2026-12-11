namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class PassingLaneRoom
{
    private readonly RouteSteps routeSteps;

    private readonly Dictionary<BuildableId, int> runOf;

    private readonly ILookup<int, SignalPoint> points;

    private readonly Dictionary<TrackEnd, Switch> switchAt;

    private PassingLaneRoom(RailLayout layout)
    {
        routeSteps = new RouteSteps(layout);
        runOf = Signalling.RunsBetweenSwitches(layout);
        points = Signalling.PointsOnRuns(Signalling.OnTrack(layout), runOf);
        switchAt = layout.Switches.ToDictionary(junction => junction.End);
    }

    public static IReadOnlyList<TrainStanding> Of(RailLayout layout, Train train, Route route) =>
        TrainErrors.CanDriveItself(train) ? new PassingLaneRoom(layout).Of(train, route) : [];

    internal static IEnumerable<TrainRisk> Risks(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        PassingLaneRoom lanes = new(layout);
        foreach ((Train train, Route route) in trains)
        {
            foreach (TrainStanding standing in lanes.Of(train, route).Where(standing => standing.RoomMetres < train.LengthMetres))
            {
                yield return standing.RiskOf(TrainRiskKind.DoesNotFitInPassingLane, train);
            }
        }
    }

    private List<TrainStanding> Of(Train train, Route route)
    {
        List<TrainStanding> standings = [];
        foreach (Leg leg in route.Legs)
        {
            IReadOnlyList<RouteStep> steps = routeSteps.Along(leg);
            for (int step = 1; step < steps.Count; step++)
            {
                if (!switchAt.TryGetValue(steps[step - 1].Left, out Switch? entering) || !entering.Branches.Contains(steps[step].Entered))
                {
                    continue;
                }

                int lane = runOf[steps[step].Track.Id];
                int beyond = step;
                while (beyond < steps.Count && runOf[steps[beyond].Track.Id] == lane)
                {
                    beyond++;
                }

                if (beyond == steps.Count
                    || !switchAt.TryGetValue(steps[beyond].Entered, out Switch? leaving)
                    || !leaving.Branches.Contains(steps[beyond - 1].Left)
                    || !HasATrackBeside(entering, leaving, steps[step].Entered, steps[beyond - 1].Left)
                    || !TwoWay(runOf[steps[step - 1].Track.Id])
                    || !TwoWay(runOf[steps[beyond].Track.Id]))
                {
                    continue;
                }

                if (Enumerable.Range(step, beyond - step).Select(entered => routeSteps.RoomAfter(steps, entered)).FirstOrDefault(found => found is not null) is not { } room)
                {
                    continue;
                }
                standings.Add(RouteSteps.StandingIn(leg, steps, room, train));
            }
        }

        return standings;
    }

    private bool TwoWay(int run) => !points[run].Any() || points[run].Any(point => point.BothWays);

    private bool HasATrackBeside(Switch entering, Switch leaving, TrackEnd taken, TrackEnd left) =>
        entering.Branches
            .Where(branch => branch != taken && runOf[branch.Track] != runOf[taken.Track])
            .Any(branch => leaving.Branches.Any(other => other != left && runOf[other.Track] == runOf[branch.Track]));
}
