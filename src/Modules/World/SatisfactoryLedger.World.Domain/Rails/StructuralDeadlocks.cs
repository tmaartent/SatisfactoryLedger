using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

internal static class StructuralDeadlocks
{
    private const int FewestBlocksInARing = 2;

    public static IEnumerable<RailDesignRisk> Of(RailLayout layout)
    {
        Dictionary<BuildableId, Track> tracks = layout.Tracks.ToDictionary(track => track.Id);
        List<Signal> onTrack = Signalling.OnTrack(layout);
        return TwoWayTrackSplitIntoBlocks(layout, tracks, onTrack).Concat(RingsOfBlocks(layout, tracks, onTrack));
    }

    private static IEnumerable<RailDesignRisk> TwoWayTrackSplitIntoBlocks(RailLayout layout, Dictionary<BuildableId, Track> tracks, List<Signal> onTrack)
    {
        Dictionary<BuildableId, int> runOf = Signalling.RunsBetweenSwitches(layout);
        foreach (IGrouping<int, SignalPoint> run in Signalling.PointsOnRuns(onTrack, runOf).Where(run => run.Any(point => point.BothWays)))
        {
            List<Track> stretch = [.. runOf.Where(entry => entry.Value == run.Key).Select(entry => tracks[entry.Key])];
            int blocks = stretch.Select(layout.BlockOf).Distinct().Count(block => !block.IsPathBlock);
            if (blocks < 2)
            {
                continue;
            }

            List<Signal> entries = Signalling.EntriesOfRun(layout, onTrack, [.. stretch.Select(track => track.Id)]);
            Signal first = (entries.Count > 0 ? entries : run.SelectMany(point => point.Signals).Select(signal => signal.Signal)).MinBy(signal => signal.Id.Id, StringComparer.Ordinal)!;
            yield return RailDesignRisk.Found(
                RailDesignRiskKind.TwoWayTrackSplitIntoBlocks,
                RailRiskSite.Stretch,
                first.Id,
                [.. stretch.Select(track => track.Id)],
                layout.FacingOf(first)!.At,
                [new DesignRiskNumber("blocks", Count: blocks), new DesignRiskNumber("length", Metres: stretch.Sum(track => track.LengthMetres))]);
        }
    }

    private static IEnumerable<RailDesignRisk> RingsOfBlocks(RailLayout layout, Dictionary<BuildableId, Track> tracks, List<Signal> onTrack)
    {
        Block Into(Signal signal) => layout.BlockOf(tracks[signal.Observed.First(end => tracks.ContainsKey(end.Track)).Track]);
        HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind = Signalling.PassedFromBehind(onTrack);
        Dictionary<Signal, List<Signal>> next = onTrack.ToDictionary(signal => signal, signal => NextSignals(layout, onTrack, fromBehind, signal));
        Dictionary<Train, HashSet<(Block From, Block Into)>> stepsOf = layout.Trains.ToDictionary(train => train, train => StepsDriven(layout.RouteOf(train)));
        HashSet<string> reported = [];
        foreach (Signal start in onTrack.Where(signal => !Into(signal).IsPathBlock))
        {
            if (ShortestRingThrough(start, next, signal => Into(signal).IsPathBlock ? 0 : 1) is not { } ring)
            {
                continue;
            }

            List<Block> blocks = [.. Enumerable.Reverse(ring).Select(Into).Distinct()];
            List<Block> stoppable = [.. blocks.Where(block => !block.IsPathBlock)];
            List<(Block From, Block Into)> steps = [.. stoppable.Select((block, place) => (block, stoppable[(place + 1) % stoppable.Count]))];
            List<Train> making = [.. layout.Trains.Where(train => steps.Any(stepsOf[train].Contains))];
            List<string> trains = [.. making.Select(train => train.Name).Order(StringComparer.Ordinal)];
            Signal first = ring.MinBy(signal => signal.Id.Id, StringComparer.Ordinal)!;
            if (stoppable.Count < FewestBlocksInARing || !EachStepHasATrainOfItsOwn(steps, making, stepsOf) || !reported.Add(string.Join(' ', stoppable.SelectMany(block => block.Tracks).Select(track => track.Id.Id).Order(StringComparer.Ordinal))))
            {
                continue;
            }

            yield return RailDesignRisk.Found(
                RailDesignRiskKind.RingOfBlocks,
                RailRiskSite.Stretch,
                first.Id,
                [.. blocks.SelectMany(block => block.Tracks).Select(track => track.Id).Distinct()],
                layout.FacingOf(first)!.At,
                [new DesignRiskNumber("blocks", Count: stoppable.Count), new DesignRiskNumber("trains", Count: trains.Count)]) with
            {
                Trains = trains,
            };
        }
    }

    private static HashSet<(Block From, Block Into)> StepsDriven(Route route)
    {
        List<Block> driven = [];
        foreach (Block block in route.Legs.SelectMany(leg => leg.Blocks).Where(block => !block.IsPathBlock))
        {
            if (driven.Count == 0 || driven[^1] != block)
            {
                driven.Add(block);
            }
        }

        return [.. driven.Zip(driven.Skip(1).Append(driven.FirstOrDefault()!)).Where(step => step.First != step.Second)];
    }

    private static bool EachStepHasATrainOfItsOwn(List<(Block From, Block Into)> steps, List<Train> trains, Dictionary<Train, HashSet<(Block From, Block Into)>> stepsOf)
    {
        Dictionary<Train, int> stepOfTrain = [];
        bool Give(int step, HashSet<Train> tried)
        {
            foreach (Train train in trains.Where(train => stepsOf[train].Contains(steps[step]) && tried.Add(train)))
            {
                if (!stepOfTrain.TryGetValue(train, out int taken) || Give(taken, tried))
                {
                    stepOfTrain[train] = step;
                    return true;
                }
            }

            return false;
        }

        return trains.Count >= steps.Count && Enumerable.Range(0, steps.Count).All(step => Give(step, []));
    }

    private static List<Signal> NextSignals(RailLayout layout, List<Signal> onTrack, HashSet<(TrackEnd Leaving, TrackEnd Entering)> fromBehind, Signal from)
    {
        HashSet<Signal> found = [];
        HashSet<TrackEnd> entered = [];
        Queue<TrackEnd> next = new(from.Observed);
        while (next.TryDequeue(out TrackEnd? into))
        {
            if (!entered.Add(into))
            {
                continue;
            }

            TrackEnd leaving = into.Opposite;
            foreach (TrackEnd joined in layout.JoinedTo(leaving))
            {
                List<Signal> passed = [.. onTrack.Where(signal => signal.Guarded.Contains(leaving) && signal.Observed.Contains(joined))];
                if (passed.Count > 0)
                {
                    found.UnionWith(passed);
                }
                else if (!fromBehind.Contains((leaving, joined)))
                {
                    next.Enqueue(joined);
                }
            }
        }

        return [.. found];
    }

    private static List<Signal>? ShortestRingThrough(Signal start, Dictionary<Signal, List<Signal>> next, Func<Signal, int> blocksEntered)
    {
        Dictionary<Signal, int> distance = [];
        Dictionary<Signal, Signal> cameFrom = [];
        LinkedList<Signal> frontier = new();
        void Reach(Signal signal, Signal from, int blocks)
        {
            distance[signal] = blocks;
            cameFrom[signal] = from;
            _ = blocksEntered(signal) == 0 ? frontier.AddFirst(signal) : frontier.AddLast(signal);
        }

        foreach (Signal first in next[start])
        {
            if (!distance.ContainsKey(first))
            {
                Reach(first, start, blocksEntered(first));
            }
        }

        HashSet<Signal> done = [];
        while (frontier.First is { } node)
        {
            frontier.RemoveFirst();
            Signal signal = node.Value;
            if (!done.Add(signal))
            {
                continue;
            }

            if (signal == start)
            {
                List<Signal> ring = [start];
                for (Signal step = cameFrom[start]; step != start; step = cameFrom[step])
                {
                    ring.Add(step);
                }

                return ring;
            }

            foreach (Signal after in next[signal])
            {
                int through = distance[signal] + blocksEntered(after);
                if (!distance.TryGetValue(after, out int known) || through < known)
                {
                    Reach(after, signal, through);
                }
            }
        }

        return null;
    }
}
