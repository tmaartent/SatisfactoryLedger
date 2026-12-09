using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

public static class DesignRisks
{
    public static DesignRiskReport Find(PipeLayout layout)
    {
        Dictionary<DesignRiskKind, KnownPipeFacts> leftOut = LeftOut(Needs, layout.Known);
        Dictionary<NeedlessPartKind, KnownPipeFacts> needlessLeftOut = LeftOut(NeedlessNeeds, layout.Known);
        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        HashSet<BuildableId> fed = [.. layout.Ends.Where(end => end.PutsIn).Select(end => end.Pipe)];
        ILookup<BuildableId, BuildableId> putIntoBy = layout.Ends.Where(end => end.PutsIn).ToLookup(end => end.Pipe, end => end.Building);
        Reaches reaches = ReachesOf(layout);
        List<DesignRisk> risks = [];
        List<NeedlessPart> needless = [];
        foreach (IReadOnlySet<BuildableId> network in layout.Networks)
        {
            List<PipeEnd> ends = [.. layout.Ends.Where(end => network.Contains(end.Pipe))];
            List<BuildableId> machines = [.. ends.Select(end => end.Building).Distinct()];
            bool unconnected = ends.All(end => end.IsStation);
            var view = new NetworkView(
                [.. layout.Parts.Where(part => network.Contains(part.Id))],
                ends,
                layout.Links.Count(link => network.Contains(link.A)),
                touching,
                fed,
                putIntoBy,
                Total(ends.Where(end => end.PutsIn)),
                reaches,
                layout.EndHeights);
            risks.AddRange(view.Parts
                .SelectMany(part => RisksOf(part, view).Select(risk => (Piece: part.Id, risk.Kind, risk.Numbers, Placement: (SecondaryOutputPlacement?)null)))
                .Concat(SecondaryOutputRisks(view))
                .Where(risk => !leftOut.ContainsKey(risk.Kind))
                .Select(risk => new DesignRisk(risk.Kind, risk.Piece, machines, unconnected, risk.Numbers, risk.Placement)));
            needless.AddRange(NeedlessPartsOf(view, layout)
                .Where(part => !needlessLeftOut.ContainsKey(part.Kind))
                .Select(part => new NeedlessPart(part.Kind, part.Piece, machines, unconnected, part.Numbers)));
        }

        return new DesignRiskReport(risks, leftOut, needless, needlessLeftOut);
    }

    private static Rate Total(IEnumerable<PipeEnd> ends) =>
        ends.DistinctBy(end => end.Building).Aggregate(Rate.Zero, (sum, end) => sum + (end.Rate ?? Rate.Zero));

    private static readonly Dictionary<DesignRiskKind, KnownPipeFacts> Needs = new()
    {
        [DesignRiskKind.PumpBuiltBackwards] = KnownPipeFacts.PumpDirection,
        [DesignRiskKind.NearTheLimit] = KnownPipeFacts.PumpDirection,
        [DesignRiskKind.BufferTooHighToFill] = KnownPipeFacts.PumpDirection,
        [DesignRiskKind.PumpWithoutPower] = KnownPipeFacts.PumpPowerAndValveDirection,
        [DesignRiskKind.ValveBuiltBackwards] = KnownPipeFacts.PumpPowerAndValveDirection,
        [DesignRiskKind.SplitWithAnUnlimitedBranch] = KnownPipeFacts.PumpPowerAndValveDirection,
        [DesignRiskKind.BuffersInARow] = KnownPipeFacts.Gases,
        [DesignRiskKind.BufferOnAGasLine] = KnownPipeFacts.Gases,
    };

    private static readonly Dictionary<NeedlessPartKind, KnownPipeFacts> NeedlessNeeds = new()
    {
        [NeedlessPartKind.PumpThatLiftsNothing] = KnownPipeFacts.PumpDirection,
        [NeedlessPartKind.PumpOnAGasLine] = KnownPipeFacts.Gases,
    };

    private static Dictionary<TKind, KnownPipeFacts> LeftOut<TKind>(Dictionary<TKind, KnownPipeFacts> needs, KnownPipeFacts known)
        where TKind : notnull =>
        needs.Where(need => !known.HasFlag(need.Value)).ToDictionary();

    private static IEnumerable<(DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers)> RisksOf(PipePart part, NetworkView view)
    {
        if (part is { Kind: PipePartKind.Pump, HasPower: false, CarriesGas: false })
        {
            yield return (DesignRiskKind.PumpWithoutPower, [new("pipes only unpowered pumps lift", Count: view.LiftedOnlyByUnpoweredPumps())]);
        }

        if (part is { IsSegment: true, CarriesGas: false } && view.HeightLeftNearTheLimit(part) is { } left)
        {
            yield return (DesignRiskKind.NearTheLimit, [new("height left", Metres: left)]);
        }

        if (part is { Kind: PipePartKind.Buffer, CarriesGas: false } && view.ShortOfTheTop(part) is { } above)
        {
            yield return (DesignRiskKind.BufferTooHighToFill, [new("top above the reach", Metres: above)]);
        }

        if (part.Kind is PipePartKind.Pump or PipePartKind.Valve && view.IsBackwards(part))
        {
            yield return (part.Kind == PipePartKind.Pump ? DesignRiskKind.PumpBuiltBackwards : DesignRiskKind.ValveBuiltBackwards, []);
        }

        if (part is { Kind: PipePartKind.Buffer, CarriesGas: false } && view.BuffersBefore(part) is > 0 and var before)
        {
            yield return (DesignRiskKind.BuffersInARow, [new("buffers before it", Count: before)]);
        }

        if (part.Kind == PipePartKind.Junction && view.UnlimitedSplit(part) is { } numbers)
        {
            yield return (DesignRiskKind.SplitWithAnUnlimitedBranch, numbers);
        }

        if (part is { Kind: PipePartKind.Buffer, CarriesGas: true })
        {
            yield return (DesignRiskKind.BufferOnAGasLine, []);
        }

        if (part is { IsSegment: true, CarriesGas: false } && view.DipBelowItsFeedLine(part) is { } dip)
        {
            yield return (DesignRiskKind.FeedPipeBelowTheInput, [new("dips below the input", Metres: dip)]);
        }

        if (view.HeapToppedBy(part) is { } heap)
        {
            yield return (DesignRiskKind.MachinesPastAHeapServedLast, [new("climbs above the junction", Metres: heap.Climb), new("the other branch's way is lower by", Metres: heap.Lower)]);
        }

        if (view.IsTrunkOfAFullTree(part))
        {
            yield return (DesignRiskKind.FullLineWithNoLoopBack, [new("put in", PerMinute: view.PutIn)]);
        }
    }

    private static IEnumerable<(BuildableId Piece, NeedlessPartKind Kind, IReadOnlyList<DesignRiskNumber> Numbers)> NeedlessPartsOf(NetworkView view, PipeLayout layout)
    {
        foreach (PipePart pump in view.Parts.Where(part => part is { Kind: PipePartKind.Pump, CarriesGas: true }))
        {
            yield return (pump.Id, NeedlessPartKind.PumpOnAGasLine, []);
        }

        HashSet<BuildableId> liftingNothing = [];
        foreach (PipePart pump in view.FurthestDownstreamFirst(view.Parts.Where(part => part is { Kind: PipePartKind.Pump, CarriesGas: false } && !view.IsBackwards(part))))
        {
            if (view.RoomLeftWithout([.. liftingNothing, pump.Id], pump, layout) is { } room)
            {
                liftingNothing.Add(pump.Id);
                yield return (pump.Id, NeedlessPartKind.PumpThatLiftsNothing, [new("room left without it", Metres: room)]);
            }
        }
    }

    private static readonly Rate ClockSlack = Rate.PerMinute(0.01m);

    private static IEnumerable<(BuildableId Piece, DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers, SecondaryOutputPlacement? Placement)> SecondaryOutputRisks(
        NetworkView view)
    {
        List<NetworkView.Entry> entries = view.SecondaryOutputEntries();
        foreach (NetworkView.Entry entry in entries.Where(entry => entry.Others.Any(other => entry.At > other.At - NetworkView.Level)))
        {
            double lowestOther = entry.Others.Min(other => other.At);
            SecondaryOutputPlacement placement = entry.At > lowestOther + NetworkView.Level ? SecondaryOutputPlacement.ComesLast : SecondaryOutputPlacement.SharesEvenly;
            yield return (
                entry.Junction,
                DesignRiskKind.SecondaryOutputNotAtTheBottom,
                [new("above the lowest other source", Metres: entry.At - lowestOther), new("other sources", Count: entry.Others.SelectMany(other => other.Sources).Distinct().Count())],
                placement);
        }

        HashSet<BuildableId> lowest = [.. entries.Where(entry => entry.Others.All(other => entry.At <= other.At - NetworkView.Level)).Select(entry => entry.Secondary.Building)];
        foreach (IGrouping<ItemId, PipeEnd> fluid in view.Ends.Where(end => end.PutsIn && end.Fluid is not null).GroupBy(end => end.Fluid!))
        {
            List<PipeEnd> feeders = [.. fluid.DistinctBy(end => end.Building)];
            List<PipeEnd> secondary = [.. feeders.Where(end => end.IsSecondaryOutput)];
            Rate putIn = Total(feeders);
            Rate taken = Total(view.Ends.Where(end => !end.PutsIn && end.Fluid == fluid.Key));
            if (secondary.Count > 0 && feeders.Count > 1 && putIn > taken + ClockSlack && secondary.FirstOrDefault(end => !lowest.Contains(end.Building)) is { } fedBack)
            {
                yield return (fedBack.Pipe, DesignRiskKind.SecondaryOutputFedBack, [new("put in", PerMinute: putIn), new("taken", PerMinute: taken)], null);
            }
        }
    }

    private sealed record Reaches(
        IReadOnlyDictionary<BuildableId, double> AtDesign,
        IReadOnlyDictionary<BuildableId, double> AtMax,
        IReadOnlyDictionary<BuildableId, double> AtMaxWithoutUnpowered,
        IReadOnlyDictionary<BuildableId, double> Tops);

    private static Reaches ReachesOf(PipeLayout layout)
    {
        HashSet<BuildableId> unpowered = [.. layout.Parts.Where(part => part is { Kind: PipePartKind.Pump, HasPower: false }).Select(part => part.Id)];
        List<PipePiece> withoutUnpowered =
        [
            .. layout.Heights.Select(piece => unpowered.Contains(piece.Id) ? piece with { Lift = null } : piece),
        ];
        return new Reaches(
            HeadLift.Reaches(layout.Heights, layout.Links, layout.Outputs, HeadLiftAt.Design),
            HeadLift.Reaches(layout.Heights, layout.Links, layout.Outputs, HeadLiftAt.Max),
            HeadLift.Reaches(withoutUnpowered, layout.Links, layout.Outputs, HeadLiftAt.Max),
            layout.Heights.ToDictionary(piece => piece.Id, piece => piece.TopMetres));
    }

    private sealed record NetworkView(
        List<PipePart> Parts,
        List<PipeEnd> Ends,
        int LinkCount,
        ILookup<BuildableId, BuildableId> Touching,
        HashSet<BuildableId> Fed,
        ILookup<BuildableId, BuildableId> PutIntoBy,
        Rate PutIn,
        Reaches Lifted,
        IReadOnlyDictionary<(BuildableId Pipe, BuildableId Next), double> EndHeights)
    {
        public const double Level = 0.5;

        public sealed record Entry(PipeEnd Secondary, BuildableId Junction, double At, List<(List<BuildableId> Sources, double At)> Others);

        public List<Entry> SecondaryOutputEntries()
        {
            List<Entry> entries = [];
            foreach (PipeEnd secondary in Ends.Where(end => end.IsSecondaryOutput && end.Fluid is not null).DistinctBy(end => end.Building))
            {
                if (!ById.TryGetValue(secondary.Pipe, out PipePart? first) || first.CarriesGas
                    || FirstJunction(secondary.Pipe) is not var (junction, arm) || !EndHeights.TryGetValue((arm, junction), out double at))
                {
                    continue;
                }

                List<(List<BuildableId> Sources, double At)> others = [];
                foreach (BuildableId other in Touching[junction].Distinct().Where(other => other != arm))
                {
                    HashSet<BuildableId> side = Side(other, junction);
                    List<PipeEnd> sources = [.. Ends.Where(end => end.PutsIn && end.Fluid == secondary.Fluid && side.Contains(end.Pipe)).DistinctBy(end => end.Building)];
                    if (sources.Any(end => end.Building == secondary.Building) || !sources.Any(end => !end.IsSecondaryOutput)
                        || !EndHeights.TryGetValue((other, junction), out double otherAt))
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

        private (BuildableId Junction, BuildableId Arm)? FirstJunction(BuildableId pipe)
        {
            HashSet<BuildableId> seen = [pipe];
            Queue<BuildableId> next = new([pipe]);
            while (next.TryDequeue(out BuildableId? piece))
            {
                ById.TryGetValue(piece, out PipePart? here);
                foreach (BuildableId touching in Touching[piece].Where(seen.Add))
                {
                    if (!ById.TryGetValue(touching, out PipePart? there)
                        || (here is { Kind: PipePartKind.Pump, Outlet: { } outlet } && touching != outlet)
                        || (there is { Kind: PipePartKind.Pump, Outlet: { } into } && into == piece))
                    {
                        continue;
                    }

                    if (there.Kind == PipePartKind.Junction)
                    {
                        return (touching, piece);
                    }

                    next.Enqueue(touching);
                }
            }

            return null;
        }

        private const double Tolerance = 0.05;

        private static readonly Rate FullMk2 = Rate.PerMinute(600);

        private const double FeedLineTolerance = 1;

        public double? DipBelowItsFeedLine(PipePart pipe) => FeedLineDips.Value.TryGetValue(pipe.Id, out double dip) ? dip : null;

        private Lazy<Dictionary<BuildableId, double>> FeedLineDips => field ??= new(() =>
        {
            List<(BuildableId Pipe, double At)> inputs = [.. InputEnds.Select(end => (end.Pipe, end.EndMetres!.Value))];
            Dictionary<BuildableId, double> dips = [];
            foreach ((BuildableId pipe, double at) in inputs)
            {
                Dictionary<BuildableId, BuildableId> cameFrom = BreadthFirst(pipe);
                IEnumerable<BuildableId> line = inputs
                    .Where(other => Math.Abs(other.At - at) <= FeedLineTolerance)
                    .SelectMany(other => RouteTo(other.Pipe, pipe, cameFrom));
                foreach (BuildableId piece in line.Distinct())
                {
                    if (ById[piece] is { IsSegment: true, BottomMetres: { } bottom } && at - bottom > FeedLineTolerance
                        && (!dips.TryGetValue(piece, out double deepest) || at - bottom > deepest))
                    {
                        dips[piece] = at - bottom;
                    }
                }
            }

            return dips;
        });

        private IEnumerable<PipeEnd> InputEnds => Ends.Where(end => !end.PutsIn && end.EndMetres is not null && ById.ContainsKey(end.Pipe));

        private Dictionary<BuildableId, BuildableId> BreadthFirst(BuildableId start, BuildableId? avoid = null, Func<PipePart, bool>? goesOn = null)
        {
            Dictionary<BuildableId, BuildableId> cameFrom = new() { [start] = start };
            Queue<BuildableId> next = new([start]);
            while (next.TryDequeue(out BuildableId? piece))
            {
                if (goesOn is not null && !goesOn(ById[piece]))
                {
                    continue;
                }

                foreach (BuildableId touching in Touching[piece].Where(touching => touching != avoid && ById.ContainsKey(touching) && cameFrom.TryAdd(touching, piece)))
                {
                    next.Enqueue(touching);
                }
            }

            return cameFrom;
        }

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

        private const double HeapTolerance = 1;

        private const double PriorityCircuitHeapMetres = 8;

        public sealed record Heap(double Climb, double Lower);

        public Heap? HeapToppedBy(PipePart piece) => Heaps.Value.GetValueOrDefault(piece.Id);

        private Lazy<Dictionary<BuildableId, Heap>> Heaps => field ??= new(() =>
        {
            Dictionary<BuildableId, Heap> heaps = [];
            if (!Parts.Any(part => Fed.Contains(part.Id)) || Parts.Any(part => part.CarriesGas))
            {
                return heaps;
            }

            foreach (PipePart junction in Parts.Where(part => part.Kind == PipePartKind.Junction))
            {
                foreach ((BuildableId top, Heap heap) in HeapsAt(junction))
                {
                    heaps.TryAdd(top, heap);
                }
            }

            return heaps;
        });

        private Lazy<Dictionary<BuildableId, double>> HighestInputOn => field ??= new(() => InputEnds
            .GroupBy(end => end.Pipe)
            .ToDictionary(group => group.Key, group => group.Max(end => end.EndMetres!.Value)));

        private IEnumerable<(BuildableId Top, Heap Heap)> HeapsAt(PipePart junction)
        {
            if (junction.TopMetres is not { } at)
            {
                yield break;
            }

            Dictionary<BuildableId, double> inputs = HighestInputOn.Value;
            List<(BuildableId Start, HashSet<BuildableId> Side)> branches =
            [
                .. Touching[junction.Id].Distinct().Where(ById.ContainsKey)
                    .Select(start => (Start: start, Side: Side(start, junction.Id)))
                    .Where(branch => !branch.Side.Overlaps(Fed) && branch.Side.Overlaps(inputs.Keys)),
            ];
            if (branches.Count < 2)
            {
                yield break;
            }

            foreach ((BuildableId start, HashSet<BuildableId> side) in branches)
            {
                if (HighestBefore(start, junction.Id) is not { TopMetres: { } top } highest)
                {
                    continue;
                }

                double climb = top - at;
                double highestInput = side.Where(inputs.ContainsKey).Max(pipe => inputs[pipe]);
                if (climb < HeapTolerance || climb >= PriorityCircuitHeapMetres || top - highestInput < HeapTolerance)
                {
                    continue;
                }

                double lowestOtherWay = branches.Where(other => other.Start != start).Min(other => LowestWayToAnInput(other.Start, junction.Id, inputs));
                if (top - lowestOtherWay >= HeapTolerance)
                {
                    yield return (highest.Id, new Heap(climb, top - lowestOtherWay));
                }
            }
        }

        private PipePart? HighestBefore(BuildableId start, BuildableId junction) =>
            BreadthFirst(start, avoid: junction, goesOn: part => part.Kind == PipePartKind.Pipe).Keys
                .Select(piece => ById[piece])
                .Where(part => part is { Kind: PipePartKind.Pipe, TopMetres: not null })
                .OrderByDescending(part => part.TopMetres).ThenByDescending(part => part.BottomMetres ?? part.TopMetres).FirstOrDefault();

        private double LowestWayToAnInput(BuildableId start, BuildableId junction, Dictionary<BuildableId, double> inputs)
        {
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

                foreach (BuildableId touching in Touching[piece].Where(touching => touching != junction && ById.ContainsKey(touching)))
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

        private double TopOf(BuildableId piece) => ById[piece].TopMetres ?? double.NegativeInfinity;

        public bool IsTrunkOfAFullTree(PipePart pipe) => FullTreeTrunk.Value == pipe.Id;

        private Lazy<BuildableId?> FullTreeTrunk => field ??= new(() =>
        {
            if (LinkCount != Parts.Count - 1 || PutIn < FullMk2 || Parts.Any(part => part.CarriesGas))
            {
                return null;
            }

            HashSet<BuildableId> inputs = [.. Ends.Where(end => !end.PutsIn).Select(end => end.Pipe)];
            List<BuildableId> sources = [.. Parts.Where(part => Fed.Contains(part.Id)).Select(part => part.Id)];
            if (inputs.Count < 2 || sources.Count == 0)
            {
                return null;
            }

            bool Separates(BuildableId trunk) => !Reached([.. sources.Where(source => source != trunk)], avoid: trunk).Overlaps(inputs);
            return Walk(sources, avoid: null)
                .Where(id => ById[id] is { IsMk2: true, IsSegment: true } && !inputs.Contains(id))
                .Cast<BuildableId?>()
                .FirstOrDefault(id => Separates(id!));
        });

        private Dictionary<BuildableId, PipePart> ById { get; } = Parts.ToDictionary(part => part.Id);

        public double? HeightLeftNearTheLimit(PipePart pipe) =>
            Lifted.Tops.TryGetValue(pipe.Id, out double top)
            && Lifted.AtDesign.TryGetValue(pipe.Id, out double design) && design < top - Tolerance
            && Lifted.AtMax.TryGetValue(pipe.Id, out double max) && max >= top - Tolerance
                ? Math.Max(0, max - top)
                : null;

        public double? ShortOfTheTop(PipePart buffer) =>
            buffer.BufferTopMetres is { } top && Lifted.AtMax.TryGetValue(buffer.Id, out double max) && max < top - Tolerance
                ? top - max
                : null;

        public int LiftedOnlyByUnpoweredPumps() => Parts.Count(part => part.IsSegment
            && Lifted.Tops.TryGetValue(part.Id, out double top)
            && Lifted.AtMax.TryGetValue(part.Id, out double max) && max >= top - Tolerance
            && !(Lifted.AtMaxWithoutUnpowered.TryGetValue(part.Id, out double without) && without >= top - Tolerance));

        public IEnumerable<PipePart> FurthestDownstreamFirst(IEnumerable<PipePart> parts) => parts
            .OrderByDescending(part => HopsFromAnOutput.Value.GetValueOrDefault(part.Id, -1))
            .ThenBy(part => part.Id.Id, StringComparer.Ordinal);

        private Lazy<Dictionary<BuildableId, int>> HopsFromAnOutput => field ??= new(() =>
        {
            Dictionary<BuildableId, int> hops = Parts.Where(part => Fed.Contains(part.Id)).ToDictionary(part => part.Id, _ => 0);
            Queue<BuildableId> walking = new(hops.Keys);
            while (walking.TryDequeue(out BuildableId? piece))
            {
                foreach (BuildableId other in Touching[piece].Where(other => !hops.ContainsKey(other)))
                {
                    hops[other] = hops[piece] + 1;
                    walking.Enqueue(other);
                }
            }

            return hops;
        });

        public double? RoomLeftWithout(HashSet<BuildableId> liftingNothing, PipePart pump, PipeLayout layout)
        {
            if (pump.Outlet is not { } outlet || !Lifted.AtDesign.ContainsKey(pump.Id))
            {
                return null;
            }

            IReadOnlyDictionary<BuildableId, double> without = HeadLift.Reaches(
                [.. layout.Heights.Select(piece => liftingNothing.Contains(piece.Id) ? piece with { Lift = null } : piece)],
                layout.Links,
                layout.Outputs,
                HeadLiftAt.Design);
            List<BuildableId> reachedBefore = [.. Parts.Select(part => part.Id).Where(id => IsReached(Lifted.AtDesign, id))];
            if (!reachedBefore.All(id => IsReached(without, id)))
            {
                return null;
            }

            HashSet<BuildableId> past = Side(outlet, pump.Id);
            List<double> room = [.. reachedBefore.Where(past.Contains).Select(id => without[id] - Lifted.Tops[id])];
            return room.Count == 0 ? null : Math.Max(0, room.Min());
        }

        private bool IsReached(IReadOnlyDictionary<BuildableId, double> reaches, BuildableId piece) =>
            Lifted.Tops.TryGetValue(piece, out double top) && reaches.TryGetValue(piece, out double reach) && reach >= top - Tolerance;

        public bool IsBackwards(PipePart part)
        {
            if (part.Outlet is not { } outlet)
            {
                return false;
            }

            bool outletFed = PutIntoBy[part.Id].Contains(outlet) || Side(outlet, part.Id).Overlaps(Fed);
            bool inletFed = PutIntoBy[part.Id].Any(building => building != outlet)
                || Touching[part.Id].Where(inlet => inlet != outlet).Any(inlet => Side(inlet, part.Id).Overlaps(Fed));
            return outletFed && !inletFed;
        }

        public int BuffersBefore(PipePart buffer)
        {
            List<BuildableId> outputs = [.. Parts.Where(part => Fed.Contains(part.Id)).Select(part => part.Id)];
            if (!Reached(outputs, avoid: null).Contains(buffer.Id))
            {
                return 0;
            }

            return Parts.Count(other => other.Kind == PipePartKind.Buffer && other.Id != buffer.Id
                && !Reached([.. outputs.Where(output => output != other.Id)], avoid: other.Id).Contains(buffer.Id));
        }

        public List<DesignRiskNumber>? UnlimitedSplit(PipePart junction)
        {
            List<PipePart?> valves =
            [
                .. Touching[junction.Id].Distinct().Where(branch => !Side(branch, junction.Id).Overlaps(Fed))
                    .Select(branch => ValveOn(branch, junction.Id)),
            ];
            if (valves.Any(valve => valve is not null) && valves.Any(valve => valve is null))
            {
                return [new("branches with a valve", Count: valves.Count(valve => valve is not null)), new("branches without", Count: valves.Count(valve => valve is null))];
            }

            if (valves.Count > 0 && valves.All(valve => valve?.FlowLimit is not null))
            {
                Rate limits = valves.Aggregate(Rate.Zero, (sum, valve) => sum + valve!.FlowLimit!);
                return limits < PutIn ? [new("valve limits", PerMinute: limits), new("put in", PerMinute: PutIn)] : null;
            }

            return null;
        }

        private PipePart? ValveOn(BuildableId branch, BuildableId junction)
        {
            HashSet<BuildableId> seen = [junction, branch];
            Queue<BuildableId> walking = new([branch]);
            while (walking.TryDequeue(out BuildableId? next))
            {
                if (!ById.TryGetValue(next, out PipePart? piece) || piece.Kind is PipePartKind.Junction or PipePartKind.Buffer)
                {
                    continue;
                }

                if (piece.Kind == PipePartKind.Valve)
                {
                    return piece;
                }

                foreach (BuildableId other in Touching[next].Where(seen.Add))
                {
                    walking.Enqueue(other);
                }
            }

            return null;
        }

        private HashSet<BuildableId> Side(BuildableId start, BuildableId avoid) => Reached([start], avoid);

        private HashSet<BuildableId> Reached(List<BuildableId> starts, BuildableId? avoid) => [.. Walk(starts, avoid)];

        private List<BuildableId> Walk(List<BuildableId> starts, BuildableId? avoid)
        {
            HashSet<BuildableId> seen = [.. starts];
            if (avoid is not null)
            {
                seen.Add(avoid);
            }

            List<BuildableId> reached = [.. starts];
            for (int next = 0; next < reached.Count; next++)
            {
                reached.AddRange(Touching[reached[next]].Where(seen.Add));
            }

            return reached;
        }
    }
}
