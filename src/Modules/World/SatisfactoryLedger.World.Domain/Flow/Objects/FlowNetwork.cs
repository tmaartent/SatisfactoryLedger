namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed class FlowNetwork
{
    private readonly Carries[] _carried;

    public FlowNetwork(IEnumerable<FlowNode> nodes, IEnumerable<Connection> connections, IEnumerable<ItemId>? fluids = null)
    {
        Nodes = nodes.ToList();
        Fluids = (fluids ?? []).ToHashSet();
        Dictionary<BuildableId, int> index = [];
        for (int i = 0; i < Nodes.Count; i++)
        {
            if (!index.TryAdd(Nodes[i].Id, i))
            {
                throw new ArgumentException($"{Nodes[i].Id} is in the network more than once", nameof(nodes));
            }
        }

        List<Connection> all = [.. connections];
        
        Edges = [.. all.Select(connection => (
            From: index.TryGetValue(connection.From, out int from) ? from : throw new ArgumentException($"{connection} starts outside the network", nameof(connections)),
            To: index.TryGetValue(connection.To, out int to) ? to : throw new ArgumentException($"{connection} ends outside the network", nameof(connections))))];
        IndexOf = index;
        Ports = [.. all.Select(connection => (connection.FromPort, connection.ToPort))];

        List<int>[] into = [.. Nodes.Select(_ => new List<int>())];
        List<int>[] outOf = [.. Nodes.Select(_ => new List<int>())];
        for (int edge = 0; edge < Edges.Count; edge++)
        {
            outOf[Edges[edge].From].Add(edge);
            into[Edges[edge].To].Add(edge);
        }

        Into = into;
        OutOf = outOf;
        _carried = [.. Edges.Select(edge => CarriedBetween(CarriesOf(edge.From), CarriesOf(edge.To)))];
    }

    public IReadOnlyList<FlowNode> Nodes { get; }

    public IReadOnlyList<(int From, int To)> Edges { get; }

    public IReadOnlyDictionary<BuildableId, int> IndexOf { get; }

    public IReadOnlySet<ItemId> Fluids { get; }

    public IReadOnlyList<(int? From, int? To)> Ports { get; }

    internal IReadOnlyList<IReadOnlyList<int>> Into { get; }

    internal IReadOnlyList<IReadOnlyList<int>> OutOf { get; }

    internal bool IsFluid(ItemId item) => Fluids.Contains(item);

    internal bool CanCarry(int edge, ItemId item) => CanCarry(edge, IsFluid(item));

    internal bool CanCarry(int edge, bool fluid) => _carried[edge] switch
    {
        Carries.Solids => !fluid,
        Carries.Fluids => fluid,
        _ => true,
    };

    internal IEnumerable<int> ReachedFrom(int node)
    {
        HashSet<int> seen = [node];
        Queue<int> next = new([node]);
        while (next.TryDequeue(out int current))
        {
            foreach (int edge in OutOf[current].Where(edge => seen.Add(Edges[edge].To)))
            {
                int to = Edges[edge].To;
                if (Nodes[to] is FlowConduit or FlowSplitter or FlowMerger)
                {
                    next.Enqueue(to);
                }

                yield return edge;
            }
        }
    }

    public IReadOnlyList<NetworkPart> Parts()
    {
        int[] root = [.. Enumerable.Range(0, Nodes.Count)];
        foreach ((int from, int to) in Edges)
        {
            root[Find(from)] = Find(to);
        }

        Dictionary<int, (List<int> Nodes, List<int> Edges)> parts = [];
        for (int node = 0; node < Nodes.Count; node++)
        {
            int part = Find(node);
            if (!parts.TryGetValue(part, out (List<int> Nodes, List<int> Edges) found))
            {
                found = ([], []);
                parts[part] = found;
            }

            found.Nodes.Add(node);
        }

        for (int edge = 0; edge < Edges.Count; edge++)
        {
            parts[Find(Edges[edge].From)].Edges.Add(edge);
        }

        return
        [
            .. parts.Values.Select(part => new NetworkPart(
                new FlowNetwork(
                    part.Nodes.Select(node => Nodes[node]),
                    part.Edges.Select(edge => new Connection(Nodes[Edges[edge].From].Id, Nodes[Edges[edge].To].Id, Ports[edge].From, Ports[edge].To)),
                    Fluids),
                part.Edges))
        ];

        int Find(int node)
        {
            while (root[node] != node)
            {
                root[node] = root[root[node]];
                node = root[node];
            }

            return node;
        }
    }

    private static Carries CarriedBetween(Carries from, Carries to) => from == Carries.Anything ? to : from;

    private Carries CarriesOf(int node) => Nodes[node] switch
    {
        FlowConduit conduit => conduit.Carries,
        FlowSplitter splitter => splitter.Carries,
        FlowMerger merger => merger.Carries,
        FlowUnknownSource source => source.Carries,
        FlowProvider provider => IsFluid(provider.Item) ? Carries.Fluids : Carries.Solids,
        _ => Carries.Anything,
    };
}
