using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Simulation;

internal sealed class ItemsOnConnections
{
    private readonly FlowNetwork _network;
    private readonly List<int>[] _out;
    private readonly Carries[] _carries;
    private readonly HashSet<ItemId>[] _items;
    private readonly Dictionary<int, double> _asked = [];
    private readonly Queue<(int Edge, ItemId Item)> _toPass = new();

    private ItemsOnConnections(FlowNetwork network)
    {
        _network = network;
        _out = [.. Enumerable.Range(0, network.Nodes.Count).Select(_ => new List<int>())];
        for (int edge = 0; edge < network.Edges.Count; edge++)
        {
            _out[network.Edges[edge].From].Add(edge);
        }

        _carries = [.. network.Edges.Select(edge => CarriedBetween(CarriesOf(edge.From), CarriesOf(edge.To)))];
        _items = [.. network.Edges.Select(_ => new HashSet<ItemId>())];
    }

    public IReadOnlyList<IReadOnlySet<ItemId>> Items => _items;

    public IReadOnlyDictionary<int, double> AskedPerMinuteOfUnknownSources => _asked;

    public static ItemsOnConnections Of(FlowNetwork network)
    {
        var items = new ItemsOnConnections(network);
        items.Enter();
        items.Pass();
        return items;
    }

    private void Enter()
    {
        for (int node = 0; node < _network.Nodes.Count; node++)
        {
            IEnumerable<ItemId> entering = _network.Nodes[node] switch
            {
                FlowProvider provider => [provider.Item],
                FlowMachine machine => machine.Production.Where(product => product.Value > 0).Select(product => product.Key),
                FlowUnknownSource source => AskedOf(node, source),
                _ => [],
            };

            foreach (ItemId item in entering)
            {
                _out[node].ForEach(edge => Offer(edge, item));
            }
        }
    }

    private void Pass()
    {
        while (_toPass.TryDequeue(out (int Edge, ItemId Item) arrived))
        {
            int at = _network.Edges[arrived.Edge].To;
            switch (_network.Nodes[at])
            {
                case FlowSplitter { Rules.Count: > 0 } sorting:
                    var rules = new SortRules(_network, sorting);
                    _out[at].Where(edge => rules.Takes(edge, arrived.Item) || rules.Overflows(edge, arrived.Item))
                        .ToList().ForEach(edge => Offer(edge, arrived.Item));
                    break;
                case FlowConduit or FlowSplitter or FlowMerger:
                    _out[at].ForEach(edge => Offer(edge, arrived.Item));
                    break;
            }
        }
    }

    private void Offer(int edge, ItemId item)
    {
        bool takes = _network.Nodes[_network.Edges[edge].To] switch
        {
            FlowMachine machine => machine.Demand.ContainsKey(item),
            FlowSink { Inventory: { } inventory } => inventory.Takes(item),
            FlowUnknownSource { Inventory: { } inventory } => inventory.Takes(item),
            _ => true,
        };
        if (CanCarry(edge, item) && takes && _items[edge].Add(item))
        {
            _toPass.Enqueue((edge, item));
        }
    }

    private HashSet<ItemId> AskedOf(int node, FlowUnknownSource source)
    {
        Dictionary<ItemId, double> asked = [];
        HashSet<int> seen = [node];
        Queue<int> next = new([node]);
        while (next.TryDequeue(out int current))
        {
            foreach (int edge in _out[current].Where(edge => seen.Add(_network.Edges[edge].To)))
            {
                switch (_network.Nodes[_network.Edges[edge].To])
                {
                    case FlowMachine machine:
                        foreach ((ItemId item, double rate) in machine.Demand.Where(demand => CanCarry(edge, demand.Key)))
                        {
                            asked[item] = asked.GetValueOrDefault(item) + rate;
                        }

                        break;
                    case FlowSink { BurnRate: { } burnRate, Burns: { Count: > 0 } fuels }:
                        Ask(fuels, burnRate, edge);
                        break;
                    case FlowUnknownSource { BurnRate: { } burnRate, Burns: { Count: > 0 } fuels }:
                        Ask(fuels, burnRate, edge);

                        break;
                    case FlowConduit or FlowSplitter or FlowMerger:
                        next.Enqueue(_network.Edges[edge].To);
                        break;
                }
            }
        }

        void Ask(IEnumerable<ItemId> items, double rate, int edge)
        {
            foreach (ItemId item in items.Where(item => CanCarry(edge, item)))
            {
                asked[item] = asked.GetValueOrDefault(item) + rate;
            }
        }

        HashSet<ItemId> held = [.. source.Stock.Where(stock => stock.Value > 0).Select(stock => stock.Key)];
        HashSet<ItemId> sends = source.Cargo is { } cargo ? [.. asked.Keys.Intersect(cargo)]
            : held.Overlaps(asked.Keys) ? [.. asked.Keys.Intersect(held)]
            : [.. asked.Keys];
        _asked[node] = sends.Sum(item => asked[item]);
        return sends;
    }

    private bool CanCarry(int edge, ItemId item) => _carries[edge] switch
    {
        Carries.Solids => !_network.Fluids.Contains(item),
        Carries.Fluids => _network.Fluids.Contains(item),
        _ => true,
    };

    private Carries CarriesOf(int node) => _network.Nodes[node] switch
    {
        FlowConduit conduit => conduit.Carries,
        FlowSplitter splitter => splitter.Carries,
        FlowMerger merger => merger.Carries,
        FlowUnknownSource source => source.Carries,
        FlowProvider provider => _network.Fluids.Contains(provider.Item) ? Carries.Fluids : Carries.Solids,
        _ => Carries.Anything,
    };

    private static Carries CarriedBetween(Carries from, Carries to) => from == Carries.Anything ? to : from;
}
