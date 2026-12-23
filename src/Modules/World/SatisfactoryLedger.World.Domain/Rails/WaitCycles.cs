using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class WaitCycles
{
    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        foreach (WaitCycle<Block, Train> cycle in WaitCycleSearch<Block, Train>.In(
            trains.SelectMany(routed => StepsWaited(routed.Route).Select(step => (step.From, step.Into, routed.Train)))))
        {
            List<Train> waiting = [.. cycle.Waiting.SelectMany(atAStep => atAStep).Distinct()];
            List<Track> tracks = [.. cycle.Places.SelectMany(block => block.Tracks)];
            Track first = tracks.MinBy(track => track.Id.Id, StringComparer.Ordinal)!;
            yield return new TrainRisk(
                TrainRiskKind.WaitCycle,
                [.. waiting.Select(train => train.Id)],
                null,
                null,
                TrainRiskSite.Blocks,
                first.Id,
                [.. tracks.Select(track => track.Id)],
                [DesignRiskNumber.Counted(cycle.Places.Count, "block", "blocks"), DesignRiskNumber.Counted(waiting.Count, "train", "trains")],
                layout.PlaceOf(new TrackEnd(first.Id, 0)).At);
        }
    }

    private static HashSet<(Block From, Block Into)> StepsWaited(Route route)
    {
        HashSet<BuildableId> stops = [.. route.Legs.SelectMany(leg => new[] { leg.From.Track, leg.To.Track })];
        List<List<Block>> runs = [];
        Leg? previous = null;
        foreach (Leg leg in route.Legs)
        {
            if (previous is null || previous.To != leg.From)
            {
                runs.Add([]);
            }

            runs[^1].AddRange(leg.Blocks.Where(block => !block.IsPathBlock || block.Tracks.Any(track => stops.Contains(track.Id))));
            previous = leg;
        }

        bool closes = previous is not null && previous.To == route.Legs[0].From;
        if (closes && runs.Count > 1)
        {
            runs[^1].AddRange(runs[0]);
            runs.RemoveAt(0);
        }

        HashSet<(Block From, Block Into)> steps = [.. runs.SelectMany(run => run.Zip(run.Skip(1))).Where(step => step.First != step.Second)];
        if (closes && runs.Count == 1 && runs[0] is [var first, .., var last] && first != last)
        {
            steps.Add((last, first));
        }

        return steps;
    }
}
