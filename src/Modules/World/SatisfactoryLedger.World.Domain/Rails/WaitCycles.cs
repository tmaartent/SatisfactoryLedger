using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class WaitCycles
{
    public static IEnumerable<TrainRisk> Of(RailLayout layout, IReadOnlyList<RoutedTrain> trains)
    {
        Dictionary<Train, HashSet<(Block From, Block Into)>> stepsOf = trains.ToDictionary(routed => routed.Train, routed => StepsWaited(routed.Route));
        Dictionary<Block, List<Block>> next = [];
        foreach ((Block from, Block into) in stepsOf.Values.SelectMany(steps => steps))
        {
            List<Block> after = next.TryGetValue(from, out List<Block>? known) ? known : next[from] = [];
            if (!after.Contains(into))
            {
                after.Add(into);
            }
        }

        HashSet<string> reported = [];
        foreach ((Block from, List<Block> after) in next)
        {
            foreach (Block into in after)
            {
                if (ShortestWay(next, into, from) is not { } cycle)
                {
                    continue;
                }

                List<(Block From, Block Into)> steps = [.. cycle.Select((block, place) => (block, cycle[(place + 1) % cycle.Count]))];
                List<Train> waiting = [.. trains.Select(routed => routed.Train).Where(train => steps.Any(stepsOf[train].Contains))];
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
    }

    private static HashSet<(Block From, Block Into)> StepsWaited(Route route)
    {
        HashSet<BuildableId> stops = [.. route.Legs.SelectMany(leg => new[] { leg.From.Track, leg.To.Track })];
        List<Block> places = [];
        foreach (Block block in route.Legs.SelectMany(leg => leg.Blocks).Where(block => !block.IsPathBlock || block.Tracks.Any(track => stops.Contains(track.Id))))
        {
            if (places.Count == 0 || places[^1] != block)
            {
                places.Add(block);
            }
        }

        return [.. places.Zip(places.Skip(1).Append(places.FirstOrDefault()!)).Where(step => step.First != step.Second)];
    }

    private static List<Block>? ShortestWay(Dictionary<Block, List<Block>> next, Block from, Block to)
    {
        Dictionary<Block, Block> cameFrom = new() { [from] = from };
        Queue<Block> frontier = new([from]);
        while (frontier.TryDequeue(out Block? block))
        {
            if (block == to)
            {
                List<Block> way = [to];
                for (Block step = to; step != from; step = cameFrom[step])
                {
                    way.Add(cameFrom[step]);
                }

                way.Reverse();
                return way;
            }

            foreach (Block after in next.GetValueOrDefault(block, []).Where(after => cameFrom.TryAdd(after, block)))
            {
                frontier.Enqueue(after);
            }
        }

        return null;
    }
}
