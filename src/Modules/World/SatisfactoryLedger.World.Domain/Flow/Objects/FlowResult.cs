namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed class FlowResult
{
    private ILookup<BuildableId, ConnectionFlow>? _into;

    public FlowResult(
        FlowNetwork network,
        IReadOnlyList<IReadOnlyDictionary<ItemId, double>> flows,
        IReadOnlyDictionary<BuildableId, MachineState> machines,
        IReadOnlyList<Bottleneck> bottlenecks,
        IReadOnlyList<UnusedSupply> unusedSupply,
        IReadOnlyList<UnknownSupply> unknownSupply,
        IReadOnlyList<FlowPart> parts)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(flows);
        ArgumentNullException.ThrowIfNull(machines);

        Connections = [.. network.Edges.Select((edge, k) => new ConnectionFlow(network.Nodes[edge.From].Id, network.Nodes[edge.To].Id, flows[k]))];
        Machines = [.. machines.Values];
        Bottlenecks = bottlenecks;
        UnusedSupply = unusedSupply;
        UnknownSupply = unknownSupply;
        Parts = parts;
    }

    public IReadOnlyList<ConnectionFlow> Connections { get; }

    public IReadOnlyList<FlowPart> Parts { get; }

    public IReadOnlyCollection<MachineState> Machines { get; }

    public IReadOnlyList<Bottleneck> Bottlenecks { get; }

    public IReadOnlyList<UnusedSupply> UnusedSupply { get; }

    public IReadOnlyList<UnknownSupply> UnknownSupply { get; }

    public IReadOnlyDictionary<BuildableId, IReadOnlyDictionary<ItemId, double>> CouldBring { get; init; } =
        new Dictionary<BuildableId, IReadOnlyDictionary<ItemId, double>>();

    public IReadOnlyDictionary<ItemId, double> Into(BuildableId id)
    {
        _into ??= Connections.ToLookup(connection => connection.To);
        Dictionary<ItemId, double> into = [];
        foreach (ConnectionFlow connection in _into[id])
        {
            foreach ((ItemId item, double rate) in connection.Items)
            {
                into[item] = into.GetValueOrDefault(item) + rate;
            }
        }

        return into;
    }
}
