using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class PassingSidingRoom
{
    public static IEnumerable<TrainRisk> Risks(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        RouteSteps routeSteps = new(layout);
        Dictionary<BuildableId, int> runOf = Signalling.RunsBetweenSwitches(layout);
        ILookup<int, SignalPoint> points = Signalling.PointsOnRuns(Signalling.OnTrack(layout), runOf);
        Dictionary<TrackEnd, Switch> switchAt = layout.Switches.ToDictionary(junction => junction.End);
        bool TwoWay(int run) => !points[run].Any() || points[run].Any(point => point.BothWays);

        foreach ((Train train, Route route) in trains)
        {
            foreach (Leg leg in route.Legs)
            {
                IReadOnlyList<RouteStep> steps = routeSteps.Along(leg);
                for (int step = 1; step < steps.Count; step++)
                {
                    if (!switchAt.TryGetValue(steps[step - 1].Left, out Switch? entering) || !entering.Branches.Contains(steps[step].Entered))
                    {
                        continue;
                    }

                    int siding = runOf[steps[step].Track.Id];
                    int beyond = step;
                    while (beyond < steps.Count && runOf[steps[beyond].Track.Id] == siding)
                    {
                        beyond++;
                    }

                    if (beyond == steps.Count
                        || !switchAt.TryGetValue(steps[beyond].Entered, out Switch? leaving)
                        || !leaving.Branches.Contains(steps[beyond - 1].Left)
                        || !HasATrackBeside(entering, leaving, steps[step].Entered, steps[beyond - 1].Left, runOf)
                        || !TwoWay(runOf[steps[step - 1].Track.Id])
                        || !TwoWay(runOf[steps[beyond].Track.Id]))
                    {
                        continue;
                    }

                    Room? room = Enumerable.Range(step, beyond - step).Select(entered => routeSteps.RoomAfter(steps, entered)).FirstOrDefault(found => found is not null);
                    if (room is not null && room.Metres < train.LengthMetres)
                    {
                        yield return new TrainRisk(
                            TrainRiskKind.PassingSidingTooShort,
                            [train.Id],
                            leg.From,
                            leg.To,
                            TrainRiskSite.Signal,
                            room.Signal.Id,
                            [.. room.Tracks.Select(track => track.Id)],
                            [new DesignRiskNumber("train length", Metres: train.LengthMetres), new DesignRiskNumber("room", Metres: room.Metres)],
                            room.Place);
                    }
                }
            }
        }
    }

    private static bool HasATrackBeside(Switch entering, Switch leaving, TrackEnd taken, TrackEnd left, Dictionary<BuildableId, int> runOf) =>
        entering.Branches
            .Where(branch => branch != taken && runOf[branch.Track] != runOf[taken.Track])
            .Any(branch => leaving.Branches.Any(other => other != left && runOf[other.Track] == runOf[branch.Track]));
}
