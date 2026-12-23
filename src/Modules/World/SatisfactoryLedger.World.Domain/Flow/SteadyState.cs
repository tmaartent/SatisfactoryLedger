using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Flow;

public static class SteadyState
{
    public const double Tolerance = 0.0001;

    public const double ConfirmedMinutes = 30;

    public const int MaxSweeps = 2_000;

    internal const int DampAfter = 50;

    public const double RunningFrom = 0.999;

    internal const double Epsilon = 1e-9;

    internal static readonly bool[] SolidsThenFluids = [false, true];

    public static FlowResult Of(FlowNetwork network, int maxSweeps = MaxSweeps, IReadOnlyList<IReadOnlyDictionary<ItemId, double>>? start = null)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSweeps);

        var flows = new IReadOnlyDictionary<ItemId, double>[network.Edges.Count];
        Dictionary<BuildableId, MachineState> machines = [];
        List<Bottleneck> bottlenecks = [];
        List<UnusedSupply> unused = [];
        List<UnknownSupply> unknown = [];
        List<FlowPart> parts = [];
        Dictionary<BuildableId, IReadOnlyDictionary<ItemId, double>> couldBring = [];

        foreach ((FlowNetwork part, IReadOnlyList<int> edges) in network.Parts())
        {
            PartResult result = new Solver(part, start is null ? null : [.. edges.Select(edge => start[edge])]).Run(maxSweeps);

            for (int k = 0; k < edges.Count; k++)
            {
                flows[edges[k]] = result.Flows[k];
            }

            foreach ((BuildableId id, MachineState state) in result.Machines)
            {
                machines[id] = state;
            }

            foreach ((BuildableId station, IReadOnlyDictionary<ItemId, double> fuels) in result.CouldBring)
            {
                couldBring[station] = fuels;
            }

            bottlenecks.AddRange(result.Bottlenecks);
            unused.AddRange(result.Unused);
            unknown.AddRange(result.Unknown);
            parts.Add(new FlowPart([.. part.Nodes.Select(node => node.Id)], result.Settled, result.Sweeps));
        }

        return new FlowResult(network, flows, machines, bottlenecks, unused, unknown, parts) { CouldBring = couldBring };
    }
}
