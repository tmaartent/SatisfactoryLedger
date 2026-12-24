using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Pipes;

public static class DesignRisks
{
    private const double Level = 0.5;

    private const double FeedLineTolerance = 1;

    private const double HeapTolerance = 1;

    private const double PriorityCircuitHeapMetres = 8;

    private static readonly Rate ClockSlack = Rate.PerMinute(0.01m);

    private static readonly Rate FullMk2 = Rate.PerMinute(600);

    public static RiskReport<DesignRiskKind, DesignRisk> Find(PipeLayout layout)
    {
        Dictionary<DesignRiskKind, KnownPipeFacts> leftOut = Enum.GetValues<DesignRiskKind>()
            .Select(kind => (Kind: kind, Missing: DesignRiskKinds.Of(kind).Needs & ~layout.Known))
            .Where(kind => kind.Missing != KnownPipeFacts.None)
            .ToDictionary(kind => kind.Kind, kind => kind.Missing);
        Reaches lifted = ReachesOf(layout);
        List<DesignRisk> risks = [];
        foreach (PipeNetwork network in PipeNetwork.Of(layout))
        {
            risks.AddRange(PartRisks(network, lifted)
                .Concat(SecondaryOutputRisks(network, layout.EndHeights))
                .Concat(PumpsThatDoNothing(network, lifted, layout))
                .Where(risk => !leftOut.ContainsKey(risk.Kind))
                .Select(risk => new DesignRisk(risk.Kind, risk.Piece, network.Machines, network.IsUnconnected, risk.Numbers, risk.Placement)));
        }

        Dictionary<DesignRiskKind, int> countOf = risks.CountBy(risk => risk.Kind).ToDictionary();
        return new RiskReport<DesignRiskKind, DesignRisk>(
            NotCheckedBecause: null,
            [
                .. Enum.GetValues<DesignRiskKind>().Select(kind => new RiskKindCount<DesignRiskKind>(
                    kind,
                    countOf.GetValueOrDefault(kind),
                    leftOut.TryGetValue(kind, out KnownPipeFacts missing) ? DesignRiskKinds.NotCheckedBecause(missing) : null)),
            ],
            risks);
    }

    private static IEnumerable<RiskFound> PartRisks(PipeNetwork network, Reaches lifted)
    {
        Lazy<Dictionary<BuildableId, double>> dips = new(() => FeedLineDips(network));
        Dictionary<BuildableId, Heap> heaps = Heaps(network);
        BuildableId? trunk = FullTreeTrunk(network);
        foreach (PipePart part in network.Parts)
        {
            foreach ((DesignRiskKind kind, IReadOnlyList<DesignRiskNumber> numbers) in RisksOf(part, network, lifted, dips, heaps, trunk))
            {
                yield return new RiskFound(part.Id, kind, numbers);
            }
        }
    }

    private static IEnumerable<(DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers)> RisksOf(
        PipePart part,
        PipeNetwork network,
        Reaches lifted,
        Lazy<Dictionary<BuildableId, double>> dips,
        Dictionary<BuildableId, Heap> heaps,
        BuildableId? trunk)
    {
        bool liquid = !network.IsGasLine;
        if (liquid && part is { Kind: PipePartKind.Pump, HasPower: false })
        {
            yield return (DesignRiskKind.PumpWithoutPower, [DesignRiskNumber.Counted(LiftedOnlyByUnpoweredPumps(network, lifted), "pipe only unpowered pumps lift", "pipes only unpowered pumps lift")]);
        }

        if (liquid && part.IsSegment && HeadLiftMetres(lifted, part, HeadLiftStatus.NearTheLimit) is { } left)
        {
            yield return (DesignRiskKind.NearTheLimit, [new("height left", Metres: left)]);
        }

        if (liquid && part.IsSegment && HeadLiftMetres(lifted, part, HeadLiftStatus.ShortOfHeadLift) is { } shortBy)
        {
            yield return (DesignRiskKind.ShortOfHeadLift, [new("how far short", Metres: shortBy)]);
        }

        if (liquid && part.Kind == PipePartKind.Buffer && ShortOfTheTop(lifted, part) is { } above)
        {
            yield return (DesignRiskKind.BufferTooHighToFill, [new("top above the reach", Metres: above)]);
        }

        if (part.Kind is PipePartKind.Pump or PipePartKind.Valve && IsBackwards(network, part))
        {
            yield return (part.Kind == PipePartKind.Pump ? DesignRiskKind.PumpBuiltBackwards : DesignRiskKind.ValveBuiltBackwards, []);
        }

        if (liquid && part.Kind == PipePartKind.Buffer && BuffersBefore(network, part) is > 0 and var before)
        {
            yield return (DesignRiskKind.BuffersInARow, [DesignRiskNumber.Counted(before, "buffer before it", "buffers before it")]);
        }

        if (part.Kind == PipePartKind.Junction && UnlimitedSplit(network, part) is { } numbers)
        {
            yield return (DesignRiskKind.SplitWithAnUnlimitedBranch, numbers);
        }

        if (network.IsGasLine && part.Kind == PipePartKind.Buffer)
        {
            yield return (DesignRiskKind.BufferOnAGasLine, []);
        }

        if (liquid && part.IsSegment && dips.Value.TryGetValue(part.Id, out double dip))
        {
            yield return (DesignRiskKind.FeedPipeBelowTheInput, [new("dips below the input", Metres: dip)]);
        }

        if (heaps.GetValueOrDefault(part.Id) is { } heap)
        {
            yield return (DesignRiskKind.MachinesPastAHeapServedLast, [new("climbs above the junction", Metres: heap.Climb), new("the other branch's way is lower by", Metres: heap.Lower)]);
        }

        if (trunk == part.Id)
        {
            yield return (DesignRiskKind.FullLineWithNoLoopBack, [new("put in", PerMinute: network.PutIn)]);
        }
    }

    private static IEnumerable<RiskFound> PumpsThatDoNothing(PipeNetwork network, Reaches lifted, PipeLayout layout)
    {
        List<PipePart> pumps = [.. network.Parts.Where(part => part.Kind == PipePartKind.Pump)];
        if (network.IsGasLine)
        {
            foreach (PipePart pump in pumps)
            {
                yield return new RiskFound(pump.Id, DesignRiskKind.PumpOnAGasLine, []);
            }

            yield break;
        }

        HashSet<BuildableId> liftingNothing = [];
        foreach (PipePart pump in FurthestDownstreamFirst(network, pumps.Where(pump => !IsBackwards(network, pump))))
        {
            if (RoomLeftWithout(network, lifted, [.. liftingNothing, pump.Id], pump, layout) is { } room)
            {
                liftingNothing.Add(pump.Id);
                yield return new RiskFound(pump.Id, DesignRiskKind.PumpThatLiftsNothing, [new("room left without it", Metres: room)]);
            }
        }
    }

    private static IEnumerable<RiskFound> SecondaryOutputRisks(PipeNetwork network, IReadOnlyDictionary<(BuildableId Pipe, BuildableId Next), double> endHeights)
    {
        if (network.IsGasLine)
        {
            yield break;
        }

        List<Entry> entries = SecondaryOutputEntries(network, endHeights);
        foreach (Entry entry in entries.Where(entry => entry.Others.Any(other => entry.At > other.At - Level)))
        {
            double lowestOther = entry.Others.Min(other => other.At);
            SecondaryOutputPlacement placement = entry.At > lowestOther + Level ? SecondaryOutputPlacement.ComesLast : SecondaryOutputPlacement.SharesEvenly;
            yield return new RiskFound(
                entry.Junction,
                DesignRiskKind.SecondaryOutputNotAtTheBottom,
                [new("above the lowest other source", Metres: entry.At - lowestOther), DesignRiskNumber.Counted(entry.Others.SelectMany(other => other.Sources).Distinct().Count(), "other source", "other sources")],
                placement);
        }

        HashSet<BuildableId> lowest = [.. entries.Where(entry => entry.Others.All(other => entry.At <= other.At - Level)).Select(entry => entry.Secondary.Building)];
        foreach (IGrouping<ItemId, PipeEnd> fluid in network.Ends.Where(end => end.PutsIn && end.Fluid is not null).GroupBy(end => end.Fluid!))
        {
            List<PipeEnd> feeders = [.. fluid.DistinctBy(end => end.Building)];
            List<PipeEnd> secondary = [.. feeders.Where(end => end.IsSecondaryOutput)];
            Rate putIn = PipeNetwork.Total(feeders);
            Rate taken = PipeNetwork.Total(network.Ends.Where(end => !end.PutsIn && end.Fluid == fluid.Key));
            if (secondary.Count > 0 && feeders.Count > 1 && putIn > taken + ClockSlack && secondary.FirstOrDefault(end => !lowest.Contains(end.Building)) is { } fedBack)
            {
                yield return new RiskFound(fedBack.Pipe, DesignRiskKind.SecondaryOutputFedBack, [new("put in", PerMinute: putIn), new("taken", PerMinute: taken)]);
            }
        }
    }

    private static List<Entry> SecondaryOutputEntries(PipeNetwork network, IReadOnlyDictionary<(BuildableId Pipe, BuildableId Next), double> endHeights)
    {
        List<Entry> entries = [];
        foreach (PipeEnd secondary in network.Ends.Where(end => end.IsSecondaryOutput && end.Fluid is not null).DistinctBy(end => end.Building))
        {
            if (!network.Contains(secondary.Pipe)
                || network.FirstJunction(secondary.Pipe) is not var (junction, arm) || !endHeights.TryGetValue((arm, junction), out double at))
            {
                continue;
            }

            List<(List<BuildableId> Sources, double At)> others = [];
            foreach (BuildableId other in network.Touching(junction).Distinct().Where(other => other != arm))
            {
                HashSet<BuildableId> side = network.Side(other, junction);
                List<PipeEnd> sources = [.. network.Ends.Where(end => end.PutsIn && end.Fluid == secondary.Fluid && side.Contains(end.Pipe)).DistinctBy(end => end.Building)];
                if (sources.Any(end => end.Building == secondary.Building) || !sources.Any(end => !end.IsSecondaryOutput)
                    || !endHeights.TryGetValue((other, junction), out double otherAt))
                {
                    continue;
                }

                others.Add(([.. sources.Select(end => end.Building)], otherAt));
            }

            if (others.Count > 0)
            {
                entries.Add(new Entry(secondary, junction, at, others));
            }
        }

        return entries;
    }

    private static Dictionary<BuildableId, double> FeedLineDips(PipeNetwork network)
    {
        List<(BuildableId Pipe, double At)> inputs = [.. InputEnds(network).Select(end => (end.Pipe, end.EndMetres!.Value))];
        Dictionary<BuildableId, double> dips = [];
        foreach ((BuildableId pipe, double at) in inputs)
        {
            Dictionary<BuildableId, BuildableId> cameFrom = network.BreadthFirst(pipe);
            IEnumerable<BuildableId> line = inputs
                .Where(other => Math.Abs(other.At - at) <= FeedLineTolerance)
                .SelectMany(other => RouteTo(other.Pipe, pipe, cameFrom));
            foreach (BuildableId piece in line.Distinct())
            {
                if (network[piece] is { IsSegment: true, BottomMetres: { } bottom } && at - bottom > FeedLineTolerance
                    && (!dips.TryGetValue(piece, out double deepest) || at - bottom > deepest))
                {
                    dips[piece] = at - bottom;
                }
            }
        }

        return dips;
    }

    private static IEnumerable<PipeEnd> InputEnds(PipeNetwork network) =>
        network.Ends.Where(end => !end.PutsIn && end.EndMetres is not null && network.Contains(end.Pipe));

    private static IEnumerable<BuildableId> RouteTo(BuildableId end, BuildableId start, Dictionary<BuildableId, BuildableId> cameFrom)
    {
        if (!cameFrom.ContainsKey(end))
        {
            yield break;
        }

        for (BuildableId piece = end; piece != start; piece = cameFrom[piece])
        {
            yield return piece;
        }

        yield return start;
    }

    private static Dictionary<BuildableId, Heap> Heaps(PipeNetwork network)
    {
        Dictionary<BuildableId, Heap> heaps = [];
        if (!network.FedParts.Any() || network.IsGasLine)
        {
            return heaps;
        }

        Dictionary<BuildableId, double> inputs = InputEnds(network)
            .GroupBy(end => end.Pipe)
            .ToDictionary(group => group.Key, group => group.Max(end => end.EndMetres!.Value));
        foreach (PipePart junction in network.Parts.Where(part => part.Kind == PipePartKind.Junction))
        {
            foreach ((BuildableId top, Heap heap) in HeapsAt(network, junction, inputs))
            {
                heaps.TryAdd(top, heap);
            }
        }

        return heaps;
    }

    private static IEnumerable<(BuildableId Top, Heap Heap)> HeapsAt(PipeNetwork network, PipePart junction, Dictionary<BuildableId, double> inputs)
    {
        if (junction.TopMetres is not { } at)
        {
            yield break;
        }

        List<(BuildableId Start, HashSet<BuildableId> Side)> branches =
        [
            .. network.Touching(junction.Id).Distinct().Where(network.Contains)
                .Select(start => (Start: start, Side: network.Side(start, junction.Id)))
                .Where(branch => !branch.Side.Overlaps(network.Fed) && branch.Side.Overlaps(inputs.Keys)),
        ];
        if (branches.Count < 2)
        {
            yield break;
        }

        foreach ((BuildableId start, HashSet<BuildableId> side) in branches)
        {
            if (HighestBefore(network, start, junction.Id) is not { TopMetres: { } top } highest)
            {
                continue;
            }

            double climb = top - at;
            double highestInput = side.Where(inputs.ContainsKey).Max(pipe => inputs[pipe]);
            if (climb < HeapTolerance || climb >= PriorityCircuitHeapMetres || top - highestInput < HeapTolerance)
            {
                continue;
            }

            double lowestOtherWay = branches.Where(other => other.Start != start).Min(other => LowestWayToAnInput(network, other.Start, junction.Id, inputs));
            if (top - lowestOtherWay >= HeapTolerance)
            {
                yield return (highest.Id, new Heap(climb, top - lowestOtherWay));
            }
        }
    }

    private static PipePart? HighestBefore(PipeNetwork network, BuildableId start, BuildableId junction) =>
        network.BreadthFirst(start, avoid: junction, goesOn: part => part.Kind == PipePartKind.Pipe).Keys
            .Select(piece => network[piece])
            .Where(part => part is { Kind: PipePartKind.Pipe, TopMetres: not null })
            .OrderByDescending(part => part.TopMetres).ThenByDescending(part => part.BottomMetres ?? part.TopMetres).FirstOrDefault();

    private static double LowestWayToAnInput(PipeNetwork network, BuildableId start, BuildableId junction, Dictionary<BuildableId, double> inputs)
    {
        double TopOf(BuildableId piece) => network[piece].TopMetres ?? double.NegativeInfinity;

        Dictionary<BuildableId, double> lowest = new() { [start] = TopOf(start) };
        PriorityQueue<BuildableId, double> next = new([(start, lowest[start])]);
        while (next.TryDequeue(out BuildableId? piece, out double way))
        {
            if (way > lowest[piece])
            {
                continue;
            }

            if (inputs.ContainsKey(piece))
            {
                return way;
            }

            foreach (BuildableId touching in network.Touching(piece).Where(touching => touching != junction && network.Contains(touching)))
            {
                double over = Math.Max(way, TopOf(touching));
                if (!lowest.TryGetValue(touching, out double known) || over < known)
                {
                    lowest[touching] = over;
                    next.Enqueue(touching, over);
                }
            }
        }

        return double.PositiveInfinity;
    }

    private static BuildableId? FullTreeTrunk(PipeNetwork network)
    {
        if (!network.IsTree || network.PutIn < FullMk2 || network.IsGasLine)
        {
            return null;
        }

        HashSet<BuildableId> inputs = [.. network.Ends.Where(end => !end.PutsIn).Select(end => end.Pipe)];
        List<BuildableId> sources = [.. network.FedParts.Select(part => part.Id)];
        if (inputs.Count < 2 || sources.Count == 0)
        {
            return null;
        }

        bool Separates(BuildableId trunk) => !network.Reached([.. sources.Where(source => source != trunk)], avoid: trunk).Overlaps(inputs);
        return network.Walk(sources, avoid: null)
            .Where(id => network[id] is { IsMk2: true, IsSegment: true } && !inputs.Contains(id))
            .Cast<BuildableId?>()
            .FirstOrDefault(id => Separates(id!));
    }

    private static double? HeadLiftMetres(Reaches lifted, PipePart pipe, HeadLiftStatus status) =>
        lifted.Statuses.GetValueOrDefault(pipe.Id) is { } headLift && headLift.Status == status ? headLift.Metres : null;

    private static double? ShortOfTheTop(Reaches lifted, PipePart buffer) =>
        buffer.BufferTopMetres is { } top && lifted.AtMax.TryGetValue(buffer.Id, out double max) && !HeadLift.Clears(max, top)
            ? top - max
            : null;

    private static int LiftedOnlyByUnpoweredPumps(PipeNetwork network, Reaches lifted) => network.Parts.Count(part => part.IsSegment
        && IsReached(lifted, lifted.AtMax, part.Id)
        && !IsReached(lifted, lifted.AtMaxWithoutUnpowered, part.Id));

    private static IEnumerable<PipePart> FurthestDownstreamFirst(PipeNetwork network, IEnumerable<PipePart> parts)
    {
        Dictionary<BuildableId, int> hops = network.FedParts.ToDictionary(part => part.Id, _ => 0);
        Queue<BuildableId> walking = new(hops.Keys);
        while (walking.TryDequeue(out BuildableId? piece))
        {
            foreach (BuildableId other in network.Touching(piece).Where(other => !hops.ContainsKey(other)))
            {
                hops[other] = hops[piece] + 1;
                walking.Enqueue(other);
            }
        }

        return parts
            .OrderByDescending(part => hops.GetValueOrDefault(part.Id, -1))
            .ThenBy(part => part.Id.Id, StringComparer.Ordinal);
    }

    private static double? RoomLeftWithout(PipeNetwork network, Reaches lifted, HashSet<BuildableId> liftingNothing, PipePart pump, PipeLayout layout)
    {
        if (pump.Outlet is not { } outlet || !lifted.AtDesign.ContainsKey(pump.Id))
        {
            return null;
        }

        IReadOnlyDictionary<BuildableId, double> without = HeadLift.Reaches(
            [.. layout.Heights.Select(piece => liftingNothing.Contains(piece.Id) ? piece with { Lift = null } : piece)],
            layout.Links,
            layout.Outputs,
            HeadLiftAt.Design);
        List<BuildableId> reachedBefore = [.. network.Parts.Select(part => part.Id).Where(id => IsReached(lifted, lifted.AtDesign, id))];
        if (!reachedBefore.All(id => IsReached(lifted, without, id)))
        {
            return null;
        }

        HashSet<BuildableId> past = network.Side(outlet, pump.Id);
        List<double> room = [.. reachedBefore.Where(past.Contains).Select(id => without[id] - lifted.Tops[id])];
        return room.Count == 0 ? null : Math.Max(0, room.Min());
    }

    private static bool IsReached(Reaches lifted, IReadOnlyDictionary<BuildableId, double> reaches, BuildableId piece) =>
        lifted.Tops.TryGetValue(piece, out double top) && reaches.TryGetValue(piece, out double reach) && HeadLift.Clears(reach, top);

    private static bool IsBackwards(PipeNetwork network, PipePart part)
    {
        if (part.Outlet is not { } outlet)
        {
            return false;
        }

        bool outletFed = network.PutIntoBy(part.Id).Contains(outlet) || network.Side(outlet, part.Id).Overlaps(network.Fed);
        bool inletFed = network.PutIntoBy(part.Id).Any(building => building != outlet)
            || network.Touching(part.Id).Where(inlet => inlet != outlet).Any(inlet => network.Side(inlet, part.Id).Overlaps(network.Fed));
        return outletFed && !inletFed;
    }

    private static int BuffersBefore(PipeNetwork network, PipePart buffer)
    {
        List<BuildableId> outputs = [.. network.FedParts.Select(part => part.Id)];
        if (!network.Reached(outputs, avoid: null).Contains(buffer.Id))
        {
            return 0;
        }

        return network.Parts.Count(other => other.Kind == PipePartKind.Buffer && other.Id != buffer.Id
            && !network.Reached([.. outputs.Where(output => output != other.Id)], avoid: other.Id).Contains(buffer.Id));
    }

    private static List<DesignRiskNumber>? UnlimitedSplit(PipeNetwork network, PipePart junction)
    {
        List<PipePart?> valves =
        [
            .. network.Touching(junction.Id).Distinct().Where(branch => !network.Side(branch, junction.Id).Overlaps(network.Fed))
                .Select(branch => ValveOn(network, branch, junction.Id)),
        ];
        if (valves.Any(valve => valve is not null) && valves.Any(valve => valve is null))
        {
            return [DesignRiskNumber.Counted(valves.Count(valve => valve is not null), "branch with a valve", "branches with a valve"), DesignRiskNumber.Counted(valves.Count(valve => valve is null), "branch without", "branches without")];
        }

        if (valves.Count > 0 && valves.All(valve => valve?.FlowLimit is not null))
        {
            Rate limits = valves.Aggregate(Rate.Zero, (sum, valve) => sum + valve!.FlowLimit!);
            return limits < network.PutIn ? [new("valve limits", PerMinute: limits), new("put in", PerMinute: network.PutIn)] : null;
        }

        return null;
    }

    private static PipePart? ValveOn(PipeNetwork network, BuildableId branch, BuildableId junction)
    {
        HashSet<BuildableId> seen = [junction, branch];
        Queue<BuildableId> walking = new([branch]);
        while (walking.TryDequeue(out BuildableId? next))
        {
            if (!network.TryGetPart(next, out PipePart? piece) || piece.Kind is PipePartKind.Junction or PipePartKind.Buffer)
            {
                continue;
            }

            if (piece.Kind == PipePartKind.Valve)
            {
                return piece;
            }

            foreach (BuildableId other in network.Touching(next).Where(seen.Add))
            {
                walking.Enqueue(other);
            }
        }

        return null;
    }

    private static Reaches ReachesOf(PipeLayout layout)
    {
        HashSet<BuildableId> unpowered = [.. layout.Parts.Where(part => part is { Kind: PipePartKind.Pump, HasPower: false }).Select(part => part.Id)];
        List<PipePiece> withoutUnpowered =
        [
            .. layout.Heights.Select(piece => unpowered.Contains(piece.Id) ? piece with { Lift = null } : piece),
        ];
        IReadOnlyDictionary<BuildableId, double> atDesign = HeadLift.Reaches(layout.Heights, layout.Links, layout.Outputs, HeadLiftAt.Design);
        IReadOnlyDictionary<BuildableId, double> atMax = HeadLift.Reaches(layout.Heights, layout.Links, layout.Outputs, HeadLiftAt.Max);
        return new Reaches(
            atDesign,
            atMax,
            HeadLift.Reaches(withoutUnpowered, layout.Links, layout.Outputs, HeadLiftAt.Max),
            layout.Heights.ToDictionary(piece => piece.Id, piece => piece.TopMetres),
            HeadLift.Statuses(layout.Heights, atDesign, atMax));
    }

    private sealed record RiskFound(BuildableId Piece, DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers, SecondaryOutputPlacement? Placement = null);

    private sealed record Entry(PipeEnd Secondary, BuildableId Junction, double At, List<(List<BuildableId> Sources, double At)> Others);

    private sealed record Heap(double Climb, double Lower);

    private sealed record Reaches(
        IReadOnlyDictionary<BuildableId, double> AtDesign,
        IReadOnlyDictionary<BuildableId, double> AtMax,
        IReadOnlyDictionary<BuildableId, double> AtMaxWithoutUnpowered,
        IReadOnlyDictionary<BuildableId, double> Tops,
        IReadOnlyDictionary<BuildableId, PieceHeadLift> Statuses);
}
