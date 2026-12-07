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
        HashSet<DesignRiskKind> leftOut = [];
        if (!layout.Known.HasFlag(KnownPipeFacts.PumpPowerAndValveDirection))
        {
            // Without them, every pump would look like it has no power, and no valve could be judged or limit read.
            leftOut.UnionWith([DesignRiskKind.PumpWithoutPower, DesignRiskKind.ValveBuiltBackwards, DesignRiskKind.SplitWithAnUnlimitedBranch]);
        }

        if (!layout.Known.HasFlag(KnownPipeFacts.PumpDirection))
        {
            leftOut.Add(DesignRiskKind.PumpBuiltBackwards);
        }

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
            Rate putIn = ends.Where(end => end.PutsIn).Aggregate(Rate.Zero, (sum, end) => sum + (end.Rate ?? Rate.Zero));
            List<PipePart> parts = [.. layout.Parts.Where(part => network.Contains(part.Id))];
            Dictionary<BuildableId, PipePart> byId = parts.ToDictionary(part => part.Id);
            foreach (PipePart part in parts)
            {
                risks.AddRange(KindsOf(part, touching, fed, putIntoBy).Where(kind => !leftOut.Contains(kind))
                    .Select(kind => new DesignRisk(kind, part.Id, machines, unconnected, [])));
                if (part is { Kind: PipePartKind.Buffer, CarriesGas: false } && InARow(part, parts, touching, fed))
                {
                    risks.Add(new DesignRisk(DesignRiskKind.BuffersInARow, part.Id, machines, unconnected, []));
                }

                if (part.Kind == PipePartKind.Junction && Split(part, byId, touching, fed, putIn) is { } numbers
                    && !leftOut.Contains(DesignRiskKind.SplitWithAnUnlimitedBranch))
                {
                    risks.Add(new DesignRisk(DesignRiskKind.SplitWithAnUnlimitedBranch, part.Id, machines, unconnected, numbers));
                }
            }
        }

        return new DesignRiskReport(risks, leftOut);
    }

    /// <summary>The design risks a piece is on its own: a pump can be both without power and built backwards.</summary>
    private static IEnumerable<DesignRiskKind> KindsOf(
        PipePart part, ILookup<BuildableId, BuildableId> touching, HashSet<BuildableId> fed, ILookup<BuildableId, BuildableId> putIntoBy)
    {
        if (part is { Kind: PipePartKind.Pump, HasPower: false })
        {
            yield return DesignRiskKind.PumpWithoutPower;
        }

        if (part.Kind is PipePartKind.Pump or PipePartKind.Valve && Backwards(part, touching, fed, putIntoBy))
        {
            yield return part.Kind == PipePartKind.Pump ? DesignRiskKind.PumpBuiltBackwards : DesignRiskKind.ValveBuiltBackwards;
        }
    }

    /// <summary>
    /// Built backwards (pp. 7, 10): walking the links without passing the piece, its outlet side reaches a fluid output
    /// and its inlet side none. Both sides reaching one (a loop, a build fed from both ends) isn't judged. A piece snapped
    /// straight onto a machine's port has that machine on one side: its outlet when the machine is what it points at.
    /// </summary>
    private static bool Backwards(
        PipePart part, ILookup<BuildableId, BuildableId> touching, HashSet<BuildableId> fed, ILookup<BuildableId, BuildableId> putIntoBy)
    {
        if (part.Outlet is not { } outlet)
        {
            return false;
        }

        bool outletFed = putIntoBy[part.Id].Contains(outlet) || Side(outlet, part.Id, touching).Overlaps(fed);
        bool inletFed = putIntoBy[part.Id].Any(building => building != outlet)
            || touching[part.Id].Where(inlet => inlet != outlet).Any(inlet => Side(inlet, part.Id, touching).Overlaps(fed));
        return outletFed && !inletFed;
    }

    /// <summary>
    /// Buffers in a row (p. 9): from a side of this buffer that a fluid output feeds, another buffer lies beyond it, so
    /// fluid must pass through this one to reach it.
    /// </summary>
    private static bool InARow(PipePart buffer, List<PipePart> network, ILookup<BuildableId, BuildableId> touching, HashSet<BuildableId> fed)
    {
        List<BuildableId> ports = [.. touching[buffer.Id].Distinct()];
        if (ports.Count < 2)
        {
            return false;
        }

        return ports.Select(port => Side(port, buffer.Id, touching)).Where(side => side.Overlaps(fed))
            .Any(side => network.Any(other => other.Kind == PipePartKind.Buffer && other.Id != buffer.Id && !side.Contains(other.Id)));
    }

    /// <summary>
    /// A split with an unlimited branch (p. 10): of a junction's branches fluid leaves by (those whose side reaches no
    /// fluid output), some have a valve and some don't; or every one has a valve with a limit, and the limits add up to
    /// less than the network's outputs put in. The numbers when it hits, else null.
    /// </summary>
    private static List<DesignRiskNumber>? Split(
        PipePart junction, Dictionary<BuildableId, PipePart> byId, ILookup<BuildableId, BuildableId> touching, HashSet<BuildableId> fed, Rate putIn)
    {
        List<PipePart?> valves =
        [
            .. touching[junction.Id].Distinct().Where(branch => !Side(branch, junction.Id, touching).Overlaps(fed))
                .Select(branch => ValveOn(branch, junction.Id, byId, touching)),
        ];
        if (valves.Any(valve => valve is not null) && valves.Any(valve => valve is null))
        {
            return [new("branches with a valve", valves.Count(valve => valve is not null), "branches"), new("branches without", valves.Count(valve => valve is null), "branches")];
        }

        if (valves.Count > 0 && valves.All(valve => valve?.FlowLimit is not null))
        {
            Rate limits = valves.Aggregate(Rate.Zero, (sum, valve) => sum + valve!.FlowLimit!);
            return limits < putIn ? [new("valve limits", limits.ToDouble(), "m³/min"), new("put in", putIn.ToDouble(), "m³/min")] : null;
        }

        return null;
    }

    /// <summary>The valve on a branch, walking its pipes, pumps and valves up to the next junction, buffer or end; null when none.</summary>
    private static PipePart? ValveOn(BuildableId branch, BuildableId junction, Dictionary<BuildableId, PipePart> byId, ILookup<BuildableId, BuildableId> touching)
    {
        HashSet<BuildableId> seen = [junction, branch];
        Queue<BuildableId> walking = new([branch]);
        while (walking.TryDequeue(out BuildableId? next))
        {
            if (!byId.TryGetValue(next, out PipePart? piece) || piece.Kind is PipePartKind.Junction or PipePartKind.Buffer)
            {
                continue;
            }

            if (piece.Kind == PipePartKind.Valve)
            {
                return piece;
            }

            foreach (BuildableId other in touching[next].Where(seen.Add))
            {
                walking.Enqueue(other);
            }
        }

        return null;
    }

    /// <summary>The pieces reached from <paramref name="start"/> along the links without passing <paramref name="avoid"/>.</summary>
    private static HashSet<BuildableId> Side(BuildableId start, BuildableId avoid, ILookup<BuildableId, BuildableId> touching)
    {
        HashSet<BuildableId> seen = [avoid, start];
        List<BuildableId> side = [start];
        for (int next = 0; next < side.Count; next++)
        {
            side.AddRange(touching[side[next]].Where(seen.Add));
        }

        return [.. side];
    }
}
