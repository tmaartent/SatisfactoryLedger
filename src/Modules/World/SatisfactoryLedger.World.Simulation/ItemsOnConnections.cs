using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Simulation;

internal sealed class ItemsOnConnections
{
    private readonly FlowNetwork _network;
    private readonly HashSet<ItemId>[] _items;
    private readonly Dictionary<int, double> _asked = [];
    private readonly Queue<(int Edge, ItemId Item)> _toPass = new();

    private ItemsOnConnections(FlowNetwork network)
    {
        _network = network;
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
                OfferEach(_network.OutOf[node], item);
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
                    OfferEach(_network.OutOf[at].Where(edge => rules.Takes(edge, arrived.Item) || rules.Overflows(edge, arrived.Item)), arrived.Item);
                    break;
                case FlowConduit or FlowSplitter or FlowMerger:
                    OfferEach(_network.OutOf[at], arrived.Item);
                    break;
            }
        }
    }

    private void OfferEach(IEnumerable<int> edges, ItemId item)
    {
        foreach (int edge in edges)
        {
            Offer(edge, item);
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
        if (_network.CanCarry(edge, item) && takes && _items[edge].Add(item))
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
            foreach (int edge in _network.OutOf[current].Where(edge => seen.Add(_network.Edges[edge].To)))
            {
                switch (_network.Nodes[_network.Edges[edge].To])
                {
                    case FlowMachine machine:
                        foreach ((ItemId item, double rate) in machine.Demand.Where(demand => _network.CanCarry(edge, demand.Key)))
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
            foreach (ItemId item in items.Where(item => _network.CanCarry(edge, item)))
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
}
