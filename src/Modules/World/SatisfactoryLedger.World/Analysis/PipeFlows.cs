using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Tracing;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Analysis;

internal static class PipeFlows
{
    public static List<PipeFlowFinding> Of(SnapshotDocument snapshot, FlowReadings readings)
    {
        IReadOnlyDictionary<string, string> hubOf = snapshot.HubOfPipePieces();
        Dictionary<string, int> capacities = snapshot.TransportTiers.ToDictionary(tier => tier.Id, tier => tier.CapacityPerMinute, StringComparer.Ordinal);
        double? CapacityOf(BuildableDocument pipe) => capacities.TryGetValue(pipe.ClassName, out int capacity) ? capacity : null;
        List<PipeFlowFinding> flows = [];
        foreach (BuildableDocument pipe in snapshot.Buildables.Where(buildable => buildable is { Kind: LogisticsKind.Pipe, Curve.Count: > 0 }))
        {
            if (readings.Carrying(BuildableId.Of(pipe.Id)) is { Count: > 0 } own)
            {
                flows.Add(new PipeFlowFinding(pipe.Id, Rounded(own), OfNetwork: false, CapacityOf(pipe)));
            }
            else if (hubOf.TryGetValue(pipe.Id, out string? hub) && readings.Carrying(BuildableId.Of(hub)) is { Count: > 0 } network)
            {
                flows.Add(new PipeFlowFinding(pipe.Id, Rounded(network), OfNetwork: true, CapacityOf(pipe)));
            }
        }

        return flows;
    }

    private static Dictionary<string, double> Rounded(IReadOnlyDictionary<ItemId, double> flows) =>
        flows.OrderBy(entry => entry.Key.Id, StringComparer.Ordinal).ToDictionary(entry => entry.Key.Id, entry => SnapshotAnalysis.Round(entry.Value));
}
