using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Flow;

internal sealed class FuelBelts
{
    private readonly FlowNetwork _network;
    private readonly Dictionary<int, FuelStop> _stops;

    private FuelBelts(FlowNetwork network)
    {
        _network = network;
        _stops = FuelStops();
    }

    public static IReadOnlyDictionary<BuildableId, CouldBring> WhatTheyCouldBring(FlowNetwork network, Solver solver, bool settled)
    {
        FuelBelts belts = new(network);
        return belts._stops.Count == 0 ? new Dictionary<BuildableId, CouldBring>() : belts.CouldBring(solver, settled);
    }

    private Dictionary<BuildableId, CouldBring> CouldBring(Solver solver, bool settled)
    {
        IReadOnlyList<IReadOnlyDictionary<ItemId, double>> offered = solver.OfferedInTurn(Fuels());
        return _stops.Values.ToDictionary(
            stop => _network.Nodes[stop.Station].Id,
            stop => new CouldBring(
                new Dictionary<ItemId, double>(offered[stop.Edge]),
                settled ? WhyUnreliable(stop, offered) : CouldBringUnreliable.NotSettled));
    }

    private Dictionary<int, HashSet<ItemId>> Fuels()
    {
        Dictionary<int, HashSet<ItemId>> fuels = [];
        for (int node = 0; node < _network.Nodes.Count; node++)
        {
            if (_network.Nodes[node] is FlowUnknownSource source)
            {
                fuels[node] = FuelsFrom(node, source);
            }
        }

        return fuels;
    }

    private HashSet<ItemId> FuelsFrom(int node, FlowUnknownSource source)
    {
        HashSet<ItemId> wanted = [];
        foreach (int belt in _network.ReachedFrom(node).Select(edge => _network.Edges[edge].To))
        {
            if (_stops.TryGetValue(belt, out FuelStop? stop) && stop.Station != node)
            {
                wanted.UnionWith(FuelsAt(stop, source));
            }
        }

        return source.Supplies(wanted);
    }

    private HashSet<ItemId> FuelsAt(FuelStop stop, FlowUnknownSource source) =>
        [.. (stop.Burns is { Count: > 0 } burns ? burns : source.Holds()).Where(fuel => _network.CanCarry(stop.Edge, fuel))];

    private CouldBringUnreliable? WhyUnreliable(FuelStop stop, IReadOnlyList<IReadOnlyDictionary<ItemId, double>> offered) =>
        ReachedBackFrom(stop, conduit => conduit.Capacity == double.PositiveInfinity).Any(node => BringsItsFuel(node, stop)) ? CouldBringUnreliable.UnknownBeltSpeed
        : ReachedBackFrom(stop, _ => true).Any(node => MixesItsFuel(node, stop, offered)) ? CouldBringUnreliable.MixedItems
        : null;

    private bool BringsItsFuel(int node, FuelStop stop) =>
        node != stop.Station && _network.Nodes[node] is FlowUnknownSource source && source.Supplies(FuelsAt(stop, source)).Count > 0;

    private bool MixesItsFuel(int node, FuelStop stop, IReadOnlyList<IReadOnlyDictionary<ItemId, double>> offered)
    {
        if (_network.Nodes[node] is not FlowSplitter { Rules: not { Count: > 0 } })
        {
            return false;
        }

        ItemId[] items = [.. _network.Into[node].SelectMany(edge => offered[edge])
            .GroupBy(offer => offer.Key, offer => offer.Value)
            .Where(offer => offer.Sum() > 0)
            .Select(offer => offer.Key)];
        return items.Length > 1 && items.Any(item => offered[stop.Edge].GetValueOrDefault(item) > 0);
    }

    private HashSet<int> ReachedBackFrom(FuelStop stop, Func<FlowConduit, bool> through)
    {
        HashSet<int> seen = [_network.Edges[stop.Edge].From];
        Queue<int> next = new(seen);
        while (next.TryDequeue(out int current))
        {
            bool goesOn = _network.Nodes[current] is FlowConduit conduit ? through(conduit) : _network.Nodes[current] is FlowSplitter or FlowMerger;
            foreach (int from in goesOn ? _network.Into[current].Select(edge => _network.Edges[edge].From).Where(seen.Add) : [])
            {
                next.Enqueue(from);
            }
        }

        return seen;
    }

    private Dictionary<int, FuelStop> FuelStops()
    {
        Dictionary<int, FuelStop> stops = [];
        for (int edge = 0; edge < _network.Edges.Count; edge++)
        {
            (int from, int to) = _network.Edges[edge];
            (BuildableId? belt, IReadOnlySet<ItemId>? burns) = _network.Nodes[to] switch
            {
                FlowSink sink => (sink.FuelBelt, sink.Burns),
                FlowUnknownSource source => (source.FuelBelt, source.Burns),
                _ => (null, null),
            };
            if (belt is not null && _network.Nodes[from].Id == belt)
            {
                stops[from] = new FuelStop(to, edge, burns);
            }
        }

        return stops;
    }
}
