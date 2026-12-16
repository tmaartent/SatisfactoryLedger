namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class PassingLaneRoom
{
    private readonly RouteSteps routeSteps;

    private readonly RailLayout layout;

    private readonly Dictionary<BuildableId, Track> tracks;

    private readonly Dictionary<TrackEnd, Switch> switchAt;

    private PassingLaneRoom(RailLayout layout)
    {
        routeSteps = new RouteSteps(layout);
        this.layout = layout;
        tracks = layout.Tracks.ToDictionary(track => track.Id);
        switchAt = layout.Switches.ToDictionary(junction => junction.End);
    }

    public static IReadOnlyList<TrainStanding> Of(RailLayout layout, Train train, Route route) =>
        TrainErrors.CanDriveItself(train) ? new PassingLaneRoom(layout).Of(train, route) : [];

    internal static IEnumerable<TrainRisk> Risks(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        PassingLaneRoom lanes = new(layout);
        return TrainStanding.RisksOf(
            TrainRiskKind.DoesNotFitInPassingLane,
            trains.SelectMany(routed => lanes.Of(routed.Train, routed.Route)
                .Where(standing => !routed.Train.FitsIn(standing.RoomMetres))
                .Select(standing => (routed.Train, standing))));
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

                RunOfTrack lane = layout.RunOf(steps[step].Track);
                int beyond = step;
                while (beyond < steps.Count && layout.RunOf(steps[beyond].Track) == lane)
                {
                    beyond++;
                }

                if (beyond == steps.Count
                    || !switchAt.TryGetValue(steps[beyond].Entered, out Switch? leaving)
                    || !leaving.Branches.Contains(steps[beyond - 1].Left)
                    || !HasATrackBeside(entering, leaving, steps[step].Entered, steps[beyond - 1].Left)
                    || !TwoWay(layout.RunOf(steps[step - 1].Track))
                    || !TwoWay(layout.RunOf(steps[beyond].Track)))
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

    private static bool TwoWay(RunOfTrack run) => run.Points.Count == 0 || run.Points.Any(point => point.BothWays);

    private bool HasATrackBeside(Switch entering, Switch leaving, TrackEnd taken, TrackEnd left) =>
        entering.Branches
            .Where(branch => branch != taken && RunOf(branch) != RunOf(taken))
            .Any(branch => leaving.Branches.Any(other => other != left && RunOf(other) == RunOf(branch)));

    private RunOfTrack RunOf(TrackEnd end) => layout.RunOf(tracks[end.Track]);
}
