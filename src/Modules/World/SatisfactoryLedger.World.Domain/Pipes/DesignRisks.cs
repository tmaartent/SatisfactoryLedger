namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>
/// The design risks of a world's pipe networks (#133): patterns the Pipeline Manual says will fail, whether or not they
/// fail in this snapshot. Not findings, which say how the snapshot runs.
/// </summary>
public static class DesignRisks
{
    public static DesignRiskReport Find(PipeLayout layout)
    {
        // Without whether pumps have power, every pump would look like it has none.
        HashSet<DesignRiskKind> leftOut = [];
        if (layout.Parts.Any(part => part is { Kind: PipePartKind.Pump, HasPower: null }))
        {
            leftOut.Add(DesignRiskKind.PumpWithoutPower);
        }

        List<DesignRisk> risks = [];
        foreach (IReadOnlySet<BuildableId> network in layout.Networks())
        {
            List<PipeEnd> ends = [.. layout.Ends.Where(end => network.Contains(end.Pipe))];
            List<BuildableId> machines = [.. ends.Select(end => end.Building).Distinct()];
            bool unconnected = ends.All(end => end.IsStation);
            risks.AddRange(layout.Parts.Where(part => network.Contains(part.Id) && !leftOut.Contains(DesignRiskKind.PumpWithoutPower) && part is { Kind: PipePartKind.Pump, HasPower: false })
                .Select(pump => new DesignRisk(DesignRiskKind.PumpWithoutPower, pump.Id, machines, unconnected)));
        }

        return new DesignRiskReport(risks, leftOut);
    }
}
