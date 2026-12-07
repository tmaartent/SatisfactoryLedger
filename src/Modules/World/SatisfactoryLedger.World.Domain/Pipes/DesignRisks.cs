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
            // Without them, every pump would look like it has no power, and no valve could be judged.
            leftOut.UnionWith([DesignRiskKind.PumpWithoutPower, DesignRiskKind.ValveBuiltBackwards]);
        }

        if (!layout.Known.HasFlag(KnownPipeFacts.PumpDirection))
        {
            leftOut.Add(DesignRiskKind.PumpBuiltBackwards);
        }

        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        HashSet<BuildableId> fed = [.. layout.Ends.Where(end => end.PutsIn).Select(end => end.Pipe)];
        List<DesignRisk> risks = [];
        foreach (IReadOnlySet<BuildableId> network in layout.Networks)
        {
            List<PipeEnd> ends = [.. layout.Ends.Where(end => network.Contains(end.Pipe))];
            List<BuildableId> machines = [.. ends.Select(end => end.Building).Distinct()];
            bool unconnected = ends.All(end => end.IsStation);
            foreach (PipePart part in layout.Parts.Where(part => network.Contains(part.Id)))
            {
                if (KindOf(part, touching, fed) is { } kind && !leftOut.Contains(kind))
                {
                    risks.Add(new DesignRisk(kind, part.Id, machines, unconnected));
                }
            }
        }

        return new DesignRiskReport(risks, leftOut);
    }

    /// <summary>The design risk a piece is on its own, or null.</summary>
    private static DesignRiskKind? KindOf(PipePart part, ILookup<BuildableId, BuildableId> touching, HashSet<BuildableId> fed) => part switch
    {
        { Kind: PipePartKind.Pump, HasPower: false } => DesignRiskKind.PumpWithoutPower,
        { Kind: PipePartKind.Pump } when Backwards(part, touching, fed) => DesignRiskKind.PumpBuiltBackwards,
        { Kind: PipePartKind.Valve } when Backwards(part, touching, fed) => DesignRiskKind.ValveBuiltBackwards,
        _ => null,
    };

    /// <summary>
    /// Built backwards (pp. 7, 10): walking the links without passing the piece, its outlet side reaches a fluid output
    /// and its inlet side none. Both sides reaching one (a loop, a build fed from both ends) isn't judged.
    /// </summary>
    private static bool Backwards(PipePart part, ILookup<BuildableId, BuildableId> touching, HashSet<BuildableId> fed) =>
        part.Outlet is { } outlet
        && Side(outlet, part.Id, touching).Overlaps(fed)
        && !touching[part.Id].Where(inlet => inlet != outlet).Any(inlet => Side(inlet, part.Id, touching).Overlaps(fed));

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
