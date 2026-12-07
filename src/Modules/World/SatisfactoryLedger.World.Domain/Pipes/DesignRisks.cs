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
        List<DesignRisk> risks = [];
        foreach (IReadOnlySet<BuildableId> network in layout.Networks)
        {
            List<PipeEnd> ends = [.. layout.Ends.Where(end => network.Contains(end.Pipe))];
            List<BuildableId> machines = [.. ends.Select(end => end.Building).Distinct()];
            bool unconnected = ends.All(end => end.IsStation);
            var view = new NetworkView(
                [.. layout.Parts.Where(part => network.Contains(part.Id))],
                touching,
                fed,
                putIntoBy,
                // Each fluid output once, however many of its pipes are on the network.
                ends.Where(end => end.PutsIn).DistinctBy(end => end.Building).Aggregate(Rate.Zero, (sum, end) => sum + (end.Rate ?? Rate.Zero)));
            risks.AddRange(view.Parts
                .SelectMany(part => RisksOf(part, view).Select(risk => (Part: part, risk.Kind, risk.Numbers)))
                .Where(risk => !leftOut.Contains(risk.Kind))
                .Select(risk => new DesignRisk(risk.Kind, risk.Part.Id, machines, unconnected, risk.Numbers)));
        }

        return new DesignRiskReport(risks, leftOut);
    }

    /// <summary>The kinds a snapshot lacks the facts for: each would otherwise judge what it can't see.</summary>
    private static HashSet<DesignRiskKind> LeftOut(KnownPipeFacts known)
    {
        HashSet<DesignRiskKind> leftOut = [];
        if (!known.HasFlag(KnownPipeFacts.PumpDirection))
        {
            leftOut.Add(DesignRiskKind.PumpBuiltBackwards);
        }

        if (!known.HasFlag(KnownPipeFacts.PumpPowerAndValveDirection))
        {
            // Every pump would look like it has no power, and no valve could be judged or its limit read.
            leftOut.UnionWith([DesignRiskKind.PumpWithoutPower, DesignRiskKind.ValveBuiltBackwards, DesignRiskKind.SplitWithAnUnlimitedBranch]);
        }

        if (!known.HasFlag(KnownPipeFacts.Gases))
        {
            // Every network would count as a liquid, and buffers on a gas line would show as in a row.
            leftOut.Add(DesignRiskKind.BuffersInARow);
        }

        return leftOut;
    }

    /// <summary>The design risks a piece is in its network, with the numbers that triggered each.</summary>
    private static IEnumerable<(DesignRiskKind Kind, IReadOnlyList<DesignRiskNumber> Numbers)> RisksOf(PipePart part, NetworkView view)
    {
        if (part is { Kind: PipePartKind.Pump, HasPower: false })
        {
            yield return (DesignRiskKind.PumpWithoutPower, []);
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
    }

    /// <summary>One pipe network as the checks walk it: its pieces, which touch, and what its fluid outputs put in.</summary>
    /// <param name="Fed">The pipes a fluid output puts fluid into, in every network.</param>
    /// <param name="PutIntoBy">Per pipe, the buildings that put fluid into it.</param>
    /// <param name="PutIn">What the network's fluid outputs put in, on paper.</param>
    private sealed record NetworkView(
        List<PipePart> Parts,
        ILookup<BuildableId, BuildableId> Touching,
        HashSet<BuildableId> Fed,
        ILookup<BuildableId, BuildableId> PutIntoBy,
        Rate PutIn)
    {
        private Dictionary<BuildableId, PipePart> ById { get; } = Parts.ToDictionary(part => part.Id);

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
        private HashSet<BuildableId> Reached(List<BuildableId> starts, BuildableId? avoid)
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

            return [.. reached];
        }
    }
}
