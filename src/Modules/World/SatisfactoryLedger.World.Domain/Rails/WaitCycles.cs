using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class WaitCycles
{
    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        Dictionary<Block, List<Block>> next = [];
        foreach ((Block from, Block into) in trains.SelectMany(routed => StepsWaited(routed.Route)))
        {
            List<Block> after = next.TryGetValue(from, out List<Block>? known) ? known : next[from] = [];
            if (!after.Contains(into))
            {
                after.Add(into);
            }
        }

        HashSet<string> reported = [];
        foreach (List<Block> cycle in CyclesIn(next))
        {
            List<Train> waiting = [.. trains.Where(routed => routed.Route.Legs.Any(leg => leg.Blocks.Any(cycle.Contains))).Select(routed => routed.Train)];
            List<Track> tracks = [.. cycle.SelectMany(block => block.Tracks)];
            if (waiting.Count < cycle.Count || !reported.Add(string.Join(' ', tracks.Select(track => track.Id.Id).Order(StringComparer.Ordinal))))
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
                [new DesignRiskNumber("blocks", Count: cycle.Count), new DesignRiskNumber("trains", Count: waiting.Count)],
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

    private static IEnumerable<List<Block>> CyclesIn(Dictionary<Block, List<Block>> next)
    {
        Dictionary<Block, int> rank = next.Keys.Select((block, place) => (Block: block, Place: place)).ToDictionary(entry => entry.Block, entry => entry.Place);
        return next.Keys.SelectMany(start => WaysBack(next, rank, [start]));
    }

    private static IEnumerable<List<Block>> WaysBack(Dictionary<Block, List<Block>> next, Dictionary<Block, int> rank, List<Block> way)
    {
        foreach (Block after in next.GetValueOrDefault(way[^1], []))
        {
            if (after == way[0])
            {
                yield return [.. way];
            }
            else if (rank.TryGetValue(after, out int place) && place > rank[way[0]] && !way.Contains(after))
            {
                foreach (List<Block> cycle in WaysBack(next, rank, [.. way, after]))
                {
                    yield return cycle;
                }
            }
        }
    }
}
