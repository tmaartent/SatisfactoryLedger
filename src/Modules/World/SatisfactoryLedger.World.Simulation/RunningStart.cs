using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Simulation;

public static class RunningStart
{
    public static IReadOnlyList<IReadOnlyDictionary<ItemId, double>> Of(FlowNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);

        var start = new IReadOnlyDictionary<ItemId, double>[network.Edges.Count];
        foreach ((FlowNetwork part, IReadOnlyList<int> edges) in network.Parts())
        {
            IReadOnlyList<IReadOnlyDictionary<ItemId, double>> flows;
            try
            {
                using var programme = new LinearProgramme(part, ItemsOnConnections.Of(part));
                programme.Keep(programme.Push, programme.Maximise(programme.Push));
                programme.Maximise(programme.Utilisation);
                flows = programme.Flows();
            }
            catch (InvalidOperationException)
            {
                flows = [.. edges.Select(_ => new Dictionary<ItemId, double>())];
            }

            for (int k = 0; k < edges.Count; k++)
            {
                start[edges[k]] = flows[k];
            }
        }

        return start;
    }
}
