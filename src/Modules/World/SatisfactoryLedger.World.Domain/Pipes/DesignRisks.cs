using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>
/// The design risks of a world's pipe networks (#133): patterns the Pipeline Manual says will fail, whether or not they
/// fail in this snapshot. Not findings, which say how the snapshot runs.
/// </summary>
public static class DesignRisks
{
    public static DesignRiskReport Find(PipeLayout layout)
    {
        HashSet<DesignRiskKind> leftOut = LeftOut(layout.Known);
        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        HashSet<BuildableId> fed = [.. layout.Ends.Where(end => end.PutsIn).Select(end => end.Pipe)];
        ILookup<BuildableId, BuildableId> putIntoBy = layout.Ends.Where(end => end.PutsIn).ToLookup(end => end.Pipe, end => end.Building);
        Reaches reaches = ReachesOf(layout);
        List<DesignRisk> risks = [];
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
                // Each fluid output once, however many of its pipes are on the network.
                Total(ends.Where(end => end.PutsIn)),
                reaches,
                layout.EndHeights);
            risks.AddRange(view.Parts
                .SelectMany(part => RisksOf(part, view).Select(risk => (Piece: part.Id, risk.Kind, risk.Numbers, Placement: (SecondaryOutputPlacement?)null)))
                .Concat(SecondaryOutputRisks(view))
                .Where(risk => !leftOut.Contains(risk.Kind))
                .Select(risk => new DesignRisk(risk.Kind, risk.Piece, machines, unconnected, risk.Numbers, risk.Placement)));
        }

        return new DesignRiskReport(risks, leftOut);
    }

    /// <summary>What these pipe ends put in or take on paper, each building once however many of its pipes are there.</summary>
    private static Rate Total(IEnumerable<PipeEnd> ends) =>
        ends.DistinctBy(end => end.Building).Aggregate(Rate.Zero, (sum, end) => sum + (end.Rate ?? Rate.Zero));

    /// <summary>The kinds a snapshot lacks the facts for: each would otherwise judge what it can't see.</summary>
    private static HashSet<DesignRiskKind> LeftOut(KnownPipeFacts known)
    {
        HashSet<DesignRiskKind> leftOut = [];
        if (!known.HasFlag(KnownPipeFacts.PumpDirection))
        {
            // Without which way pumps push, every pipe past one would look above the head lift.
            leftOut.UnionWith([DesignRiskKind.PumpBuiltBackwards, DesignRiskKind.NearTheLimit, DesignRiskKind.BufferTooHighToFill]);
        }

        if (!known.HasFlag(KnownPipeFacts.PumpPowerAndValveDirection))
        {
            // Every pump would look like it has no power, and no valve could be judged or its limit read.
            leftOut.UnionWith([DesignRiskKind.PumpWithoutPower, DesignRiskKind.ValveBuiltBackwards, DesignRiskKind.SplitWithAnUnlimitedBranch]);
        }

        if (!known.HasFlag(KnownPipeFacts.Gases))
        {
            // Every network would count as a liquid, and buffers on a gas line would show as in a row.
            leftOut.UnionWith([DesignRiskKind.BuffersInARow, DesignRiskKind.BufferOnAGasLine]);
        }

        return leftOut;
    }

    /// <summary>The design risks a piece is in its network, with the numbers that triggered each.</summary>
    private static IEnumerable<(DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers)> RisksOf(PipePart part, NetworkView view)
    {
        if (part is { Kind: PipePartKind.Pump, HasPower: false })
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

        if (part is { IsSegment: true, CarriesGas: false } && view.DipBelowItsInput(part) is { } dip)
        {
            yield return (DesignRiskKind.FeedPipeBelowTheInput, [new("dips below the input", Metres: dip)]);
        }

        if (view.IsTrunkOfAFullTree(part))
        {
            yield return (DesignRiskKind.FullLineWithNoLoopBack, [new("put in", PerMinute: view.PutIn)]);
        }
    }

    /// <summary>
    /// How much more must be put in than taken before it counts as too much: a clock the game shows as 58.3333 % takes
    /// 34.998 m³/min on paper where the player matched 35.
    /// </summary>
    private static readonly Rate ClockSlack = Rate.PerMinute(0.01m);

    /// <summary>
    /// The network's secondary outputs (VIP, p. 16; rule 33, p. 14): each judged where it enters, at the first junction
    /// its own pipe reaches; and a network fed back, put more into than taken, where not every secondary output enters
    /// at the bottom.
    /// </summary>
    private static IEnumerable<(BuildableId Piece, DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers, SecondaryOutputPlacement? Placement)> SecondaryOutputRisks(
        NetworkView view)
    {
        List<NetworkView.Entry> entries = view.SecondaryOutputEntries();
        foreach (NetworkView.Entry entry in entries.Where(entry => entry.Others.Any(other => entry.At > other.At - NetworkView.Level)))
        {
            // One verdict per secondary output: it comes last as soon as one other source comes in lower.
            double lowestOther = entry.Others.Min(other => other.At);
            SecondaryOutputPlacement placement = entry.At > lowestOther + NetworkView.Level ? SecondaryOutputPlacement.ComesLast : SecondaryOutputPlacement.SharesEvenly;
            yield return (
                entry.Junction,
                DesignRiskKind.SecondaryOutputNotAtTheBottom,
                [new("above the lowest other source", Metres: entry.At - lowestOther), new("other sources", Count: entry.Others.SelectMany(other => other.Sources).Distinct().Count())],
                placement);
        }

        // When every secondary output comes in lowest, the other source gives way, not the machine (#133, 2026-12-07).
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

    /// <summary>
    /// How high fluid reaches in each piece (BR-A22): at the design head lift, at the max, and at the max with pumps that
    /// have no power line lifting nothing (rule 6's comparison).
    /// </summary>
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
            // Lifting nothing, it passes on what reaches it: with a lift of 0 m it would still raise the reach to its own top.
            .. layout.Heights.Select(piece => unpowered.Contains(piece.Id) ? piece with { Lift = null } : piece),
        ];
        return new Reaches(
            HeadLift.Reaches(layout.Heights, layout.Links, layout.Outputs, HeadLiftAt.Design),
            HeadLift.Reaches(layout.Heights, layout.Links, layout.Outputs, HeadLiftAt.Max),
            HeadLift.Reaches(withoutUnpowered, layout.Links, layout.Outputs, HeadLiftAt.Max),
            layout.Heights.ToDictionary(piece => piece.Id, piece => piece.TopMetres));
    }

    /// <summary>One pipe network as the checks walk it: its pieces, which touch, and what its fluid outputs put in.</summary>
    /// <param name="Fed">The pipes a fluid output puts fluid into, in every network.</param>
    /// <param name="PutIntoBy">Per pipe, the buildings that put fluid into it.</param>
    /// <param name="PutIn">What the network's fluid outputs put in, on paper.</param>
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
        /// <summary>How near two pipe ends at a junction count as level, in metres: a port sits 1 m above or below the centre.</summary>
        public const double Level = 0.5;

        /// <summary>Where a secondary output enters its network: the first junction its pipe reaches, and the other sources' arms there.</summary>
        public sealed record Entry(PipeEnd Secondary, BuildableId Junction, double At, List<(List<BuildableId> Sources, double At)> Others);

        /// <summary>
        /// Each secondary output on a liquid line, at the first junction its own pipe reaches (never back through a pump),
        /// against the junction's other arms that carry another source of its fluid. An arm that also reaches the secondary
        /// output itself is a loop, and isn't compared.
        /// </summary>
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

        /// <summary>The first junction a pipe run reaches from <paramref name="pipe"/>, and the piece it comes in by; fluid doesn't go back through a pump.</summary>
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

        /// <summary>How far below a top a reach must be to count as below it: the save's heights are floats.</summary>
        private const double Tolerance = 0.05;

        /// <summary>What a Mk.2 pipe carries at most: a line fed this much is full (pp. 11, 13).</summary>
        private static readonly Rate FullMk2 = Rate.PerMinute(600);

        /// <summary>How far an input's own pipe may dip below its end at the machine (p. 13), in metres.</summary>
        private const double Dip = 1;

        /// <summary>
        /// A feed pipe below the input (p. 13): this pipe is an input's own, and its lowest point is more than 1 m below
        /// its end at the machine. How far below, or null.
        /// </summary>
        public double? DipBelowItsInput(PipePart pipe) =>
            pipe.BottomMetres is { } bottom
            && Ends.FirstOrDefault(end => end.Pipe == pipe.Id && !end.PutsIn) is { EndMetres: { } end } && end - bottom > Dip
                ? end - bottom
                : null;

        /// <summary>
        /// A full line with no loop back (pp. 11, 13): the network has no loop, its outputs put in a full Mk.2 or more,
        /// it feeds two or more inputs, and this Mk.2 pipe is a trunk every path from the outputs to the inputs passes. The
        /// first such pipe walking out from the outputs is the network's one hit. Not on a gas line: #102 leaves gases out,
        /// their problems being capacity.
        /// </summary>
        public bool IsTrunkOfAFullTree(PipePart pipe) => FullTreeTrunk.Value == pipe.Id;

        /// <summary>The network's full-tree trunk, worked out once: null when it has none.</summary>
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

        /// <summary>
        /// Near the limit (p. 5): fluid reaches the pipe's top at the max head lift but not at the design head lift. How
        /// much height is left before the max, or null.
        /// </summary>
        public double? HeightLeftNearTheLimit(PipePart pipe) =>
            Lifted.Tops.TryGetValue(pipe.Id, out double top)
            && Lifted.AtDesign.TryGetValue(pipe.Id, out double design) && design < top - Tolerance
            && Lifted.AtMax.TryGetValue(pipe.Id, out double max) && max >= top - Tolerance
                ? Math.Max(0, max - top)
                : null;

        /// <summary>A buffer too high to fill (p. 9): how far its top is above the reach at it at the max head lift, or null.</summary>
        public double? ShortOfTheTop(PipePart buffer) =>
            buffer.BufferTopMetres is { } top && Lifted.AtMax.TryGetValue(buffer.Id, out double max) && max < top - Tolerance
                ? top - max
                : null;

        /// <summary>The network's pipes fluid reaches at the max head lift only while pumps without power still lift.</summary>
        public int LiftedOnlyByUnpoweredPumps() => Parts.Count(part => part.IsSegment
            && Lifted.Tops.TryGetValue(part.Id, out double top)
            && Lifted.AtMax.TryGetValue(part.Id, out double max) && max >= top - Tolerance
            && !(Lifted.AtMaxWithoutUnpowered.TryGetValue(part.Id, out double without) && without >= top - Tolerance));

        /// <summary>
        /// Built backwards (pp. 7, 10): walking the links without passing the piece, its outlet side reaches a fluid
        /// output and its inlet side none. Both sides reaching one (a loop, a build fed from both ends) isn't judged. A
        /// piece snapped straight onto a machine's port has that machine on one side: its outlet when the machine is
        /// what it points at.
        /// </summary>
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

        /// <summary>
        /// Buffers in a row (p. 9): how many other buffers every path from a fluid output to this one passes through.
        /// Zero when nothing feeds it, or when fluid can reach it around each of them.
        /// </summary>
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

        /// <summary>
        /// A split with an unlimited branch (p. 10): of a junction's branches fluid leaves by (those whose side reaches
        /// no fluid output), some have a valve and some don't; or every one has a valve with a limit, and the limits add
        /// up to less than the network's outputs put in. The numbers when it hits, else null.
        /// </summary>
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

        /// <summary>The valve on a branch, walking its pipes, pumps and valves up to the next junction, buffer or end; null when none.</summary>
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

        /// <summary>The pieces reached from <paramref name="start"/> along the links without passing <paramref name="avoid"/>.</summary>
        private HashSet<BuildableId> Side(BuildableId start, BuildableId avoid) => Reached([start], avoid);

        /// <summary>The pieces reached from <paramref name="starts"/> along the links, never passing <paramref name="avoid"/>.</summary>
        private HashSet<BuildableId> Reached(List<BuildableId> starts, BuildableId? avoid) => [.. Walk(starts, avoid)];

        /// <summary>The pieces reached from <paramref name="starts"/>, nearest first, never passing <paramref name="avoid"/>.</summary>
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
