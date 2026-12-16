using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class WaitCycles
{
    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        Dictionary<(Block From, Block Into), List<Train>> waitingAt = [];
        foreach (RoutedTrain routed in trains)
        {
            foreach ((Block From, Block Into) step in StepsWaited(routed.Route))
            {
                List<Train> waiting = waitingAt.TryGetValue(step, out List<Train>? known) ? known : waitingAt[step] = [];
                waiting.Add(routed.Train);
            }
        }

        Dictionary<Block, List<Block>> next = waitingAt.Keys.GroupBy(step => step.From).ToDictionary(group => group.Key, group => group.Select(step => step.Into).ToList());
        HashSet<string> reported = [];
        foreach (List<Block> cycle in CyclesIn(next, waitingAt))
        {
            List<Train> waiting = [.. Enumerable.Range(0, cycle.Count).SelectMany(at => waitingAt[(cycle[at], cycle[(at + 1) % cycle.Count])]).Distinct()];
            List<Track> tracks = [.. cycle.SelectMany(block => block.Tracks)];
            if (!reported.Add(string.Join(' ', tracks.Select(track => track.Id.Id).Order(StringComparer.Ordinal))))
            {
                continue;
            }

            Track first = tracks.MinBy(track => track.Id.Id, StringComparer.Ordinal)!;
            yield return new TrainRisk(
                TrainRiskKind.WaitCycle,
                [.. waiting.Select(train => train.Id)],
                null,
                null,
                TrainRiskSite.Blocks,
                first.Id,
                [.. tracks.Select(track => track.Id)],
                [DesignRiskNumber.Counted(cycle.Count, "block", "blocks"), DesignRiskNumber.Counted(waiting.Count, "train", "trains")],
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

    private static IEnumerable<List<Block>> CyclesIn(Dictionary<Block, List<Block>> next, Dictionary<(Block From, Block Into), List<Train>> waitingAt)
    {
        Dictionary<Block, int> rank = next.Keys.Select((block, order) => (Block: block, Order: order)).ToDictionary(entry => entry.Block, entry => entry.Order);
        return next.Keys.SelectMany(start => WaysBack(next, rank, waitingAt, [start], []));
    }

    private static IEnumerable<List<Block>> WaysBack(
        Dictionary<Block, List<Block>> next,
        Dictionary<Block, int> rank,
        Dictionary<(Block From, Block Into), List<Train>> waitingAt,
        List<Block> way,
        List<List<Train>> waitingOnTheWay)
    {
        foreach (Block after in next.GetValueOrDefault(way[^1], []))
        {
            bool closes = after == way[0];
            if (!closes && (!rank.TryGetValue(after, out int order) || order < rank[way[0]] || way.Contains(after)))
            {
                continue;
            }

            List<List<Train>> waiting = [.. waitingOnTheWay, waitingAt[(way[^1], after)]];
            if (!EachHasATrainOfItsOwn(waiting))
            {
                continue;
            }

            if (closes)
            {
                yield return [.. way];
            }
            else
            {
                foreach (List<Block> cycle in WaysBack(next, rank, waitingAt, [.. way, after], waiting))
                {
                    yield return cycle;
                }
            }
        }
    }

    private static bool EachHasATrainOfItsOwn(List<List<Train>> waiting)
    {
        Dictionary<Train, int> holding = [];
        bool Assign(int step, HashSet<Train> tried)
        {
            foreach (Train train in waiting[step].Where(tried.Add))
            {
                if (!holding.TryGetValue(train, out int other) || Assign(other, tried))
                {
                    holding[train] = step;
                    return true;
                }
            }

            return false;
        }

        return Enumerable.Range(0, waiting.Count).All(step => Assign(step, []));
    }
}
