using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Flow;

internal sealed class Solver
{
    private readonly FlowNetwork _network;
    private readonly List<int>[] _in;
    private readonly List<int>[] _out;
    private readonly Dictionary<ItemId, double>[] _flow;
    private readonly Dictionary<ItemId, double>[] _offered;
    private readonly double[] _accept;
    private readonly double[] _spare;
    private readonly Carries[] _carries;
    private readonly int[] _order;
    private readonly Dictionary<ItemId, double>[] _asked;

    private readonly int[] _loopOf;

    private readonly HashSet<ItemId>[] _loopMakes;

    private readonly HashSet<int> _selfFed;

    private readonly Dictionary<int, FuelStop> _fuelStops;
    private readonly Dictionary<BuildableId, MachineState> _machines = [];

    public Solver(FlowNetwork network, IReadOnlyList<IReadOnlyDictionary<ItemId, double>>? start = null)
    {
        _network = network;
        int nodes = network.Nodes.Count;
        int edges = network.Edges.Count;
        _in = [.. Enumerable.Range(0, nodes).Select(_ => new List<int>())];
        _out = [.. Enumerable.Range(0, nodes).Select(_ => new List<int>())];
        for (int edge = 0; edge < edges; edge++)
        {
            _out[network.Edges[edge].From].Add(edge);
            _in[network.Edges[edge].To].Add(edge);
        }

        _flow = [.. Enumerable.Range(0, edges).Select(_ => new Dictionary<ItemId, double>())];
        _offered = [.. Enumerable.Range(0, edges).Select(_ => new Dictionary<ItemId, double>())];
        _accept = [.. Enumerable.Repeat(double.PositiveInfinity, edges)];
        _spare = new double[edges];
        _carries = [.. network.Edges.Select(edge => CarriedBetween(CarriesOf(edge.From), CarriesOf(edge.To)))];
        _order = ForwardOrder();
        _asked = [.. Enumerable.Range(0, nodes).Select(AskedItems)];
        _selfFed = SelfFed();
        _fuelStops = FuelStops();
        _loopOf = Loops();
        _loopMakes = [.. Enumerable.Range(0, _loopOf.Length == 0 ? 0 : _loopOf.Max() + 1).Select(loop => Enumerable.Range(0, nodes)
            .Where(node => _loopOf[node] == loop && network.Nodes[node] is FlowMachine)
            .SelectMany(node => ((FlowMachine)network.Nodes[node]).Production.Keys)
            .ToHashSet())];
        PrimeLoops();
        if (start is not null)
        {
            PrimeFrom(start);
        }
    }

    private void PrimeFrom(IReadOnlyList<IReadOnlyDictionary<ItemId, double>> start)
    {
        for (int edge = 0; edge < start.Count; edge++)
        {
            foreach ((ItemId item, double rate) in start[edge].Where(entry => entry.Value > 0 && CanCarry(edge, entry.Key)))
            {
                _offered[edge][item] = Math.Max(_offered[edge].GetValueOrDefault(item), rate);
                _flow[edge][item] = Math.Max(_flow[edge].GetValueOrDefault(item), rate);
            }
        }
    }

    private void PrimeLoops()
    {
        int[] loopOf = _loopOf;
        for (int node = 0; node < _network.Nodes.Count; node++)
        {
            if (loopOf[node] < 0 || _network.Nodes[node] is not FlowMachine machine)
            {
                continue;
            }

            foreach (int edge in _in[node])
            {
                bool inside = loopOf[_network.Edges[edge].From] == loopOf[node];
                foreach ((ItemId item, double demand) in machine.Demand.Where(demand =>
                             demand.Value > 0 && CanCarry(edge, demand.Key) && (!inside || _loopMakes[loopOf[node]].Contains(demand.Key))))
                {
                    _offered[edge][item] = Math.Max(_offered[edge].GetValueOrDefault(item), demand);
                }
            }

            foreach ((ItemId item, double rate) in machine.Production.Where(product => product.Value > 0))
            {
                HashSet<int> seen = [node];
                Queue<int> next = new([node]);
                while (next.TryDequeue(out int current))
                {
                    foreach (int edge in _out[current])
                    {
                        int to = _network.Edges[edge].To;
                        if (loopOf[to] != loopOf[node] || !CanCarry(edge, item))
                        {
                            continue;
                        }

                        _offered[edge][item] = Math.Max(_offered[edge].GetValueOrDefault(item), rate);
                        _flow[edge][item] = Math.Max(_flow[edge].GetValueOrDefault(item), rate);
                        if (_network.Nodes[to] is not FlowMachine && seen.Add(to))
                        {
                            next.Enqueue(to);
                        }
                    }
                }
            }
        }
    }

    private HashSet<int> SelfFed()
    {
        HashSet<int> selfFed = [];
        for (int station = 0; station < _network.Nodes.Count; station++)
        {
            if (_network.Nodes[station] is not FlowUnknownSource)
            {
                continue;
            }

            HashSet<int> seen = [station];
            Queue<int> next = new([station]);
            while (next.TryDequeue(out int current))
            {
                foreach (int edge in _out[current])
                {
                    int to = _network.Edges[edge].To;
                    if (to == station)
                    {
                        selfFed.Add(edge);
                    }
                    else if (_network.Nodes[to] is FlowConduit or FlowSplitter or FlowMerger && seen.Add(to))
                    {
                        next.Enqueue(to);
                    }
                }
            }
        }

        return selfFed;
    }

    private int[] Loops()
    {
        int count = _network.Nodes.Count;
        int[] index = [.. Enumerable.Repeat(-1, count)];
        int[] low = new int[count];
        bool[] onStack = new bool[count];
        int[] loopOf = [.. Enumerable.Repeat(-1, count)];
        Stack<int> stack = new();
        int counter = 0;
        int loops = 0;

        for (int start = 0; start < count; start++)
        {
            if (index[start] >= 0)
            {
                continue;
            }

            Stack<(int Node, int Next)> frames = new();
            frames.Push((start, 0));
            index[start] = low[start] = counter++;
            stack.Push(start);
            onStack[start] = true;
            while (frames.Count > 0)
            {
                (int node, int next) = frames.Pop();
                if (next < _out[node].Count)
                {
                    frames.Push((node, next + 1));
                    int to = _network.Edges[_out[node][next]].To;
                    if (index[to] < 0)
                    {
                        index[to] = low[to] = counter++;
                        stack.Push(to);
                        onStack[to] = true;
                        frames.Push((to, 0));
                    }
                    else if (onStack[to])
                    {
                        low[node] = Math.Min(low[node], index[to]);
                    }

                    continue;
                }

                if (frames.TryPeek(out (int Node, int Next) parent))
                {
                    low[parent.Node] = Math.Min(low[parent.Node], low[node]);
                }

                if (low[node] != index[node])
                {
                    continue;
                }

                List<int> part = [];
                int member;
                do
                {
                    member = stack.Pop();
                    onStack[member] = false;
                    part.Add(member);
                } while (member != node);

                if (part.Count > 1 && part.Any(id => _network.Nodes[id] is FlowMachine))
                {
                    part.ForEach(id => loopOf[id] = loops);
                    loops++;
                }
            }
        }

        return loopOf;
    }

    public PartResult Run(int maxSweeps)
    {
        double[] previous = new double[_flow.Length];
        int sweep = 0;
        int calm = 0;
        while (sweep < maxSweeps && calm < 2)
        {
            sweep++;
            double[] accepted = (double[])_accept.Clone();
            double[] spared = (double[])_spare.Clone();
            Backward();
            if (sweep > SteadyState.DampAfter)
            {
                Damp(_accept, accepted);
                Damp(_spare, spared);
            }

            Forward(Offering.WhatOthersLeave);

            double change = 0;
            for (int edge = 0; edge < _flow.Length; edge++)
            {
                double total = Total(_flow[edge]);
                change = Math.Max(change, Math.Abs(total - previous[edge]));
                previous[edge] = total;
            }

            calm = change < SteadyState.Tolerance ? calm + 1 : 0;
        }

        PartResult settled = new(
            [.. _flow.Select(items => new Dictionary<ItemId, double>(items))],
            new Dictionary<BuildableId, MachineState>(_machines),
            Bottlenecks(),
            Unused(),
            Unknown(),
            Settled: calm >= 2,
            sweep);
        return _fuelStops.Count == 0 ? settled : settled with { CouldBring = WhatBeltsCouldBring(settled.Settled) };
    }

    private Dictionary<BuildableId, CouldBring> WhatBeltsCouldBring(bool settled)
    {
        Forward(Offering.TheTurnOfEach);
        return _fuelStops.Values.ToDictionary(
            stop => _network.Nodes[stop.Station].Id,
            stop => new CouldBring(
                new Dictionary<ItemId, double>(_offered[stop.Edge]),
                settled ? WhyUnreliable(stop) : CouldBringUnreliable.NotSettled));
    }

    private CouldBringUnreliable? WhyUnreliable(FuelStop stop) =>
        ReachedBackFrom(stop, conduit => conduit.Capacity == double.PositiveInfinity).Any(node => BringsItsFuel(node, stop)) ? CouldBringUnreliable.UnknownBeltSpeed
        : ReachedBackFrom(stop, _ => true).Any(node => MixesItsFuel(node, stop)) ? CouldBringUnreliable.MixedItems
        : null;

    private bool BringsItsFuel(int node, FuelStop stop) =>
        node != stop.Station && _network.Nodes[node] is FlowUnknownSource source && SuppliedBy(source, FuelsAt(stop, source)).Count > 0;

    private bool MixesItsFuel(int node, FuelStop stop)
    {
        if (_network.Nodes[node] is not FlowSplitter { Rules: not { Count: > 0 } })
        {
            return false;
        }

        ItemId[] items = [.. Offered(node).Where(offer => offer.Value > 0).Select(offer => offer.Key)];
        return items.Length > 1 && items.Any(item => _offered[stop.Edge].GetValueOrDefault(item) > 0);
    }

    private HashSet<int> ReachedBackFrom(FuelStop stop, Func<FlowConduit, bool> through)
    {
        HashSet<int> seen = [_network.Edges[stop.Edge].From];
        Queue<int> next = new(seen);
        while (next.TryDequeue(out int current))
        {
            bool goesOn = _network.Nodes[current] is FlowConduit conduit ? through(conduit) : _network.Nodes[current] is FlowSplitter or FlowMerger;
            foreach (int from in goesOn ? _in[current].Select(edge => _network.Edges[edge].From).Where(seen.Add) : [])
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

    private void Backward()
    {
        for (int i = _order.Length - 1; i >= 0; i--)
        {
            int node = _order[i];
            switch (_network.Nodes[node])
            {
                case FlowSink sink:
                    TakeEverything(node, sink.Burns, sink.LeftoversOnly, sink.BurnRate, sink.Inventory);
                    break;
                case FlowUnknownSource source:
                    TakeEverything(node, source.Burns, burnRate: source.BurnRate, inventory: source.Inventory);
                    break;
                case FlowConduit conduit:
                    double firm = Math.Min(conduit.Capacity, AcceptedDownstream(node));
                    ShareInputs(node, firm, Math.Min(Left(conduit.Capacity, firm), SpareDownstream(node)));
                    break;
                case FlowSplitter { Rules.Count: > 0 } sorting:
                    List<int> receiving =
                    [
                        .. _out[node].Where(edge => RulesAt(sorting, edge).Any(rule => rule.Kind != SortRuleKind.None))
                    ];
                    ShareInputs(node, receiving.Sum(edge => _accept[edge]), receiving.Sum(edge => _spare[edge]));
                    break;
                case FlowSplitter or FlowMerger:
                    ShareInputs(node, AcceptedDownstream(node), SpareDownstream(node));
                    break;
                case FlowMachine machine:
                    AcceptForMachine(node, machine);
                    _in[node].ForEach(edge => _spare[edge] = 0);
                    break;
            }
        }
    }

    private static void Damp(double[] now, double[] before)
    {
        for (int edge = 0; edge < now.Length; edge++)
        {
            if (!double.IsPositiveInfinity(now[edge]) && !double.IsPositiveInfinity(before[edge]))
            {
                now[edge] = (now[edge] + before[edge]) / 2;
            }
        }
    }

    private double AcceptedDownstream(int node) => _out[node].Sum(edge => _accept[edge]);

    private double SpareDownstream(int node) => _out[node].Sum(edge => _spare[edge]);

    private double Room(int edge) => _accept[edge] + _spare[edge];

    private static double Left(double capacity, double used) =>
        double.IsPositiveInfinity(capacity) ? double.PositiveInfinity : Math.Max(0, capacity - used);

    private void TakeEverything(int node, IReadOnlySet<ItemId>? burns, bool leftoversOnly = false,
        double? burnRate = null, Inventory? inventory = null)
    {
        List<int> fuelInputs = [];
        List<int> arrivingInputs = [];
        HashSet<ItemId> arriving = [];
        foreach (int edge in _in[node])
        {
            if (_selfFed.Contains(edge))
            {
                _accept[edge] = 0;
                _spare[edge] = 0;
                continue;
            }

            List<ItemId> items = [.. _offered[edge].Where(entry => entry.Value > 0).Select(entry => entry.Key)];
            if (inventory is not null && items.Count > 0 && !items.Any(item => double.IsPositiveInfinity(inventory.TakesPerMinute(item))))
            {
                _accept[edge] = 0;
                _spare[edge] = 0;
                if (items.Any(inventory.Takes))
                {
                    arrivingInputs.Add(edge);
                    arriving.UnionWith(items.Where(inventory.Takes));
                }

                continue;
            }

            bool fuel = burns is { Count: > 0 } && items.Count > 0 && items.All(burns.Contains);
            if (fuel && burnRate is not null)
            {
                fuelInputs.Add(edge);
                _spare[edge] = 0;
                continue;
            }

            bool spare = leftoversOnly || fuel;
            _accept[edge] = spare ? 0 : double.PositiveInfinity;
            _spare[edge] = spare ? double.PositiveInfinity : 0;
        }

        if (fuelInputs.Count > 0)
        {
            Share(fuelInputs, burnRate!.Value, _accept, new int[fuelInputs.Count]);
        }

        if (arrivingInputs.Count > 0)
        {
            Share(arrivingInputs, arriving.Sum(inventory!.TakesPerMinute), leftoversOnly ? _spare : _accept, new int[arrivingInputs.Count]);
        }
    }

    private void ShareInputs(int node, double available, double spare)
    {
        int[] priorities =
        [
            .. _in[node].Select(edge => 2 * PriorityOf(node, edge)
                + (_offered[edge].Any(entry => entry.Value > 0 && FromOwnLoop(node, edge, entry.Key)) ? 1 : 0))
        ];
        Share(_in[node], available, _accept, priorities);
        Share(_in[node], spare, _spare, priorities);
    }

    private bool FromOwnLoop(int node, int edge, ItemId item) =>
        _loopOf[node] >= 0 && _loopOf[_network.Edges[edge].From] == _loopOf[node] && _loopMakes[_loopOf[node]].Contains(item);

    private int PriorityOf(int node, int edge) =>
        _network.Nodes[node] is FlowMerger { Priorities: { Count: > 0 } priorities }
        && _network.Ports[edge].To is int port && port < priorities.Count
            ? priorities[port]
            : 0;

    private void Share(List<int> inputs, double available, double[] accept, int[] priorities)
    {
        if (inputs.Count == 1)
        {
            accept[inputs[0]] = available;
            return;
        }

        double[] taken = Prioritised(available, [.. inputs.Select(edge => Total(_offered[edge]))], priorities);
        double[] used = [.. inputs.Select((edge, k) => accept == _accept ? Math.Min(taken[k], Total(_flow[edge])) : taken[k])];
        double total = used.Sum();
        for (int k = 0; k < inputs.Count; k++)
        {
            accept[inputs[k]] = available - (total - used[k]);
        }
    }

    private static double[] Prioritised(double available, double[] offers, int[] priorities)
    {
        double[] taken = new double[offers.Length];
        double left = available;
        foreach (int priority in priorities.Distinct().OrderDescending())
        {
            int[] group = [.. Enumerable.Range(0, offers.Length).Where(k => priorities[k] == priority)];
            double[] share = Waterfill(left, [.. group.Select(k => offers[k])]);
            for (int j = 0; j < group.Length; j++)
            {
                taken[group[j]] = share[j];
            }

            left = Left(left, share.Sum());
        }

        return taken;
    }

    private void AcceptForMachine(int node, FlowMachine machine)
    {
        (double outputs, _) = OutputRoom(node, machine);
        Dictionary<ItemId, double> offered = Offered(node);
        List<int> inputs = _in[node];
        double[] accept = new double[inputs.Count];
        bool[] clogged = new bool[inputs.Count];
        List<ItemId>[] brings = new List<ItemId>[inputs.Count];

        for (int k = 0; k < inputs.Count; k++)
        {
            int edge = inputs[k];
            brings[k] = [.. _offered[edge].Where(entry => entry.Value > 0).Select(entry => entry.Key)];
            if (brings[k].Count == 0)
            {
                brings[k] = [.. machine.Demand.Keys.Where(item => CanCarry(edge, item))];
            }

            clogged[k] = brings[k].Any(item => !machine.Demand.ContainsKey(item));
        }

        foreach ((ItemId item, double demand) in machine.Demand)
        {
            List<int> bringing =
                [.. Enumerable.Range(0, inputs.Count).Where(k => !clogged[k] && brings[k].Contains(item))];
            if (bringing.Count == 0)
            {
                continue;
            }

            double needed = demand * Math.Min(outputs, ScarcestOtherThan(machine, offered, item));
            double[] taken = Prioritised(
                needed,
                [
                    .. bringing.Select(k =>
                        _offered[inputs[k]].TryGetValue(item, out double offer) && offer > 0
                            ? offer
                            : double.PositiveInfinity)
                ],
                [.. bringing.Select(k => FromOwnLoop(node, inputs[k], item) ? 1 : 0)]);
            double[] used = [.. taken.Select((share, j) => Math.Min(share, _flow[inputs[bringing[j]]].GetValueOrDefault(item)))];
            double total = used.Sum();
            for (int j = 0; j < bringing.Count; j++)
            {
                accept[bringing[j]] += needed - (total - used[j]);
            }
        }

        for (int k = 0; k < inputs.Count; k++)
        {
            _accept[inputs[k]] = clogged[k] ? 0 : accept[k];
        }
    }

    private (double Room, ItemId? Item) OutputRoom(int node, FlowMachine machine)
    {
        (double Room, ItemId? Item) tightest = (1, null);
        foreach (bool fluid in SteadyState.SolidsThenFluids)
        {
            List<ItemId> products = HoldingBack(machine, fluid);
            double making = products.Sum(product => machine.Production[product]);
            if (making <= 0)
            {
                continue;
            }

            double room = Math.Min(1, _out[node].Where(edge => CanCarry(edge, fluid)).Sum(Room) / making);
            if (room < tightest.Room)
            {
                tightest = (room, products[0]);
            }
        }

        return tightest;
    }

    private List<ItemId> HoldingBack(FlowMachine machine, bool fluid) =>
    [
        .. machine.Production.Where(product => product.Value > 0 && IsFluid(product.Key) == fluid && machine.Leaving?.Contains(product.Key) != true)
            .Select(product => product.Key)
    ];

    private Dictionary<ItemId, double> BlockedProducts(int node, FlowMachine machine)
    {
        Dictionary<ItemId, double> blocked = [];
        foreach (bool fluid in SteadyState.SolidsThenFluids)
        {
            List<ItemId> products = HoldingBack(machine, fluid);
            double making = products.Sum(product => machine.Production[product]);
            if (making <= 0)
            {
                continue;
            }

            double room = Math.Min(1, _out[node].Where(edge => CanCarry(edge, fluid)).Sum(Room) / making);
            if (room < SteadyState.RunningFrom)
            {
                products.ForEach(product => blocked[product] = room);
            }
        }

        return blocked;
    }

    private Dictionary<ItemId, double> Supplied(int node) => SumOver(_in[node], _flow);

    private Dictionary<ItemId, double> Offered(int node) => SumOver(_in[node], _offered);

    private static Dictionary<ItemId, double> SumOver(List<int> edges, Dictionary<ItemId, double>[] perEdge)
    {
        Dictionary<ItemId, double> sum = [];
        foreach (int edge in edges)
        {
            foreach ((ItemId item, double rate) in perEdge[edge])
            {
                sum[item] = sum.GetValueOrDefault(item) + rate;
            }
        }

        return sum;
    }

    private static double ScarcestOtherThan(FlowMachine machine, Dictionary<ItemId, double> offered, ItemId except) =>
        machine.Demand.Where(demand => demand.Key != except && demand.Value > 0)
            .Select(demand => ShareOf(machine, demand.Key, offered.GetValueOrDefault(demand.Key), demand.Value))
            .Append(1)
            .Min();

    private void Forward(Offering offering)
    {
        foreach (int node in _order)
        {
            switch (_network.Nodes[node])
            {
                case FlowProvider provider:
                    Dictionary<ItemId, double> offer = new() { [provider.Item] = provider.Offer };
                    Send(node, offer, offer, offering);
                    break;
                case FlowUnknownSource source:
                    SendAsked(node, offering == Offering.TheTurnOfEach ? FuelsFrom(node, source) : [], offering);
                    break;
                case FlowSplitter { Rules.Count: > 0 } sorting:
                    SendSorted(node, sorting, Supplied(node), Offered(node), offering);
                    break;
                case FlowConduit conduit:
                    Send(node, Supplied(node), AtMost(Offered(node), conduit.Capacity), offering);
                    break;
                case FlowSplitter or FlowMerger:
                    Send(node, Supplied(node), Offered(node), offering);
                    break;
                case FlowMachine machine:
                    Run(node, machine, offering);
                    break;
            }
        }
    }

    private void SendAsked(int node, HashSet<ItemId> fuels, Offering offering)
    {
        Dictionary<ItemId, double> asked = _asked[node].Where(entry => entry.Value > 0).ToDictionary(entry => entry.Key, entry => entry.Value);
        if (asked.Count == 0 && fuels.Count == 0)
        {
            return;
        }

        double weight = asked.Values.Sum();

        double total = _out[node].Sum(Room);
        if (double.IsPositiveInfinity(total))
        {
            total = 0;
        }

        double offer = Math.Max(total, fuels.Count == 0 ? _out[node].Sum(CanCarryAtMost) : KnownBeltsCarry(node, [node]));
        Dictionary<ItemId, double> sending =
            asked.ToDictionary(entry => entry.Key, entry => total * entry.Value / weight);
        Dictionary<ItemId, double> offerAsked =
            asked.ToDictionary(entry => entry.Key, entry => offer * entry.Value / weight);
        Send(node, sending, fuels.Count == 0 ? offerAsked : RoomForFuel(asked, sending, offer, fuels), offering);
    }

    private static Dictionary<ItemId, double> RoomForFuel(
        Dictionary<ItemId, double> asked, Dictionary<ItemId, double> sending, double offer, HashSet<ItemId> fuels)
    {
        var offering = sending.Where(entry => !fuels.Contains(entry.Key)).ToDictionary(entry => entry.Key, entry => Math.Min(entry.Value, asked[entry.Key]));
        double left = Math.Max(0, offer - Total(offering));
        foreach (ItemId fuel in fuels)
        {
            offering[fuel] = left / fuels.Count;
        }

        return offering;
    }

    private static Dictionary<ItemId, double> AtMost(Dictionary<ItemId, double> offer, double capacity)
    {
        double total = Total(offer);
        return total <= capacity
            ? offer
            : offer.ToDictionary(entry => entry.Key, entry => entry.Value * capacity / total);
    }

    private double CanCarryAtMost(int edge) => _network.Nodes[_network.Edges[edge].To] switch
    {
        FlowConduit { Capacity: < double.PositiveInfinity } conduit => conduit.Capacity,
        _ when !double.IsPositiveInfinity(Room(edge)) => Room(edge),
        _ => 0,
    };

    private double KnownBeltsCarry(int node, HashSet<int> seen)
    {
        double carry = 0;
        foreach (int edge in _out[node])
        {
            int to = _network.Edges[edge].To;
            bool passesOn = _network.Nodes[to] is FlowConduit { Capacity: double.PositiveInfinity } or FlowSplitter or FlowMerger;
            carry += !passesOn ? CanCarryAtMost(edge) : seen.Add(to) ? KnownBeltsCarry(to, seen) : 0;
        }

        return carry;
    }

    private void Run(int node, FlowMachine machine, Offering offering)
    {
        if (machine.Demand.Count == 0 && machine.Production.Count == 0)
        {
            _machines[machine.Id] = new MachineState(machine.Id, 0, MachineLimit.NoRecipe, null);
            return;
        }

        (double inputs, _) = Scarcest(machine, Supplied(node));
        (double offeredShare, ItemId? scarcest) = Scarcest(machine, Offered(node));
        (double outputs, ItemId? blocked) = OutputRoom(node, machine);
        double utilisation = Math.Min(inputs, outputs);

        (MachineLimit limit, ItemId? item) = utilisation >= SteadyState.RunningFrom ? (MachineLimit.None, (ItemId?)null)
            : outputs < offeredShare - SteadyState.Epsilon ? (MachineLimit.OutputBlocked, blocked ?? machine.Production.Keys.First())
            : (MachineLimit.Starved, scarcest);
        Dictionary<ItemId, double> offered = Offered(node);
        Dictionary<ItemId, double> shortOf = machine.Demand
            .Where(demand => demand.Value > 0)
            .Select(demand => (Item: demand.Key,
                Share: ShareOf(machine, demand.Key, offered.GetValueOrDefault(demand.Key), demand.Value)))
            .Where(input => input.Share < SteadyState.RunningFrom)
            .ToDictionary(input => input.Item, input => input.Share);
        if (limit == MachineLimit.Starved && shortOf.Count == 0 && Scarcest(machine, Supplied(node)) is (var arriving, { } starvedOf))
        {
            item = starvedOf;
            shortOf[starvedOf] = Math.Min(1, arriving);
        }

        _machines[machine.Id] = new MachineState(machine.Id, Math.Min(1, utilisation), limit, item, shortOf,
            BlockedProducts(node, machine));

        Send(node,
            machine.Production.ToDictionary(product => product.Key, product => product.Value * utilisation),
            machine.Production.ToDictionary(product => product.Key, product => product.Value * offeredShare), offering);
    }

    private static double ShareOf(FlowMachine machine, ItemId item, double has, double demand) =>
        machine.Stocked?.Contains(item) == true ? 1 : Math.Min(1, has / demand);

    private static (double Share, ItemId? Item) Scarcest(FlowMachine machine, Dictionary<ItemId, double> per) =>
        machine.Demand
            .Where(demand => demand.Value > 0)
            .Select(demand => (Share: ShareOf(machine, demand.Key, per.GetValueOrDefault(demand.Key), demand.Value),
                Item: (ItemId?)demand.Key))
            .Append((Share: 1.0, Item: null))
            .MinBy(entry => entry.Share);

    private void Send(int node, Dictionary<ItemId, double> items, Dictionary<ItemId, double> offer, Offering offering)
    {
        List<int> outputs = _out[node];
        foreach (int edge in outputs)
        {
            _flow[edge].Clear();
            _offered[edge].Clear();
        }

        double[] room = [.. outputs.Select(edge => _accept[edge])];
        double[] spare = [.. outputs.Select(edge => _spare[edge])];
        foreach (bool fluid in SteadyState.SolidsThenFluids)
        {
            Dictionary<ItemId, double> sending = OfForm(items, fluid);
            Dictionary<ItemId, double> offerOfForm = OfForm(offer, fluid);
            if (sending.Count == 0 && offerOfForm.Count == 0)
            {
                continue;
            }

            bool[] carries = [.. outputs.Select(edge => CanCarry(edge, fluid))];
            double total = Total(sending);
            double[] takes = [.. Enumerable.Range(0, outputs.Count).Select(k => carries[k] ? room[k] : 0)];
            double[] firm = Waterfill(total, takes);
            double[] extra = Waterfill(total - firm.Sum(),
                [.. Enumerable.Range(0, outputs.Count).Select(k => carries[k] ? spare[k] : 0)]);
            double[] sent = [.. Enumerable.Range(0, outputs.Count).Select(k => firm[k] + extra[k])];
            double allFirm = firm.Sum();
            double offerTotal = Total(offerOfForm);
            for (int k = 0; k < outputs.Count; k++)
            {
                if (!carries[k])
                {
                    continue;
                }

                if (total > 0)
                {
                    foreach ((ItemId item, double rate) in sending)
                    {
                        _flow[outputs[k]][item] = rate * sent[k] / total;
                    }
                }

                double offeredHere = offering == Offering.TheTurnOfEach
                    ? EvenTurn(k, offerTotal, takes)
                    : Math.Max(0, offerTotal - (allFirm - firm[k]));
                if (offerTotal > 0)
                {
                    foreach ((ItemId item, double rate) in offerOfForm)
                    {
                        _offered[outputs[k]][item] = rate * offeredHere / offerTotal;
                    }
                }

                room[k] -= firm[k];
                spare[k] -= extra[k];
            }
        }
    }

    private IEnumerable<SortRule> RulesAt(FlowSplitter splitter, int edge) =>
        _network.Ports[edge].From is { } port ? splitter.Rules!.Where(rule => rule.Output == port) : [];

    private void SendSorted(int node, FlowSplitter splitter, Dictionary<ItemId, double> items,
        Dictionary<ItemId, double> offer, Offering offering)
    {
        List<int> outputs = _out[node];
        foreach (int edge in outputs)
        {
            _flow[edge].Clear();
            _offered[edge].Clear();
        }

        List<SortRule>[] rules = [.. outputs.Select(edge => RulesAt(splitter, edge).ToList())];
        HashSet<ItemId> named =
            [.. splitter.Rules!.Where(rule => rule.Kind == SortRuleKind.Item).Select(rule => rule.Item!)];

        bool Takes(int k, ItemId item) => CanCarry(outputs[k], item) && rules[k].Any(rule => rule.Kind switch
        {
            SortRuleKind.Any => true,
            SortRuleKind.Item => rule.Item == item,
            SortRuleKind.AnyUndefined => !named.Contains(item),
            _ => false,
        });

        bool Overflows(int k, ItemId item) =>
            CanCarry(outputs[k], item) && rules[k].Any(rule => rule.Kind == SortRuleKind.Overflow);

        double[] room = [.. outputs.Select(edge => _accept[edge])];
        double[] spare = [.. outputs.Select(edge => _spare[edge])];
        var groups = items.Keys.Union(offer.Keys)
            .GroupBy(item => string.Join(",",
                Enumerable.Range(0, outputs.Count).Select(k => Takes(k, item) ? "t" : Overflows(k, item) ? "o" : "-")))
            .OrderBy(group => group.Key, StringComparer.Ordinal);

        foreach (IGrouping<string, ItemId> group in groups)
        {
            ItemId first = group.First();
            bool[] takes = [.. Enumerable.Range(0, outputs.Count).Select(k => Takes(k, first))];
            bool[] overflows = [.. Enumerable.Range(0, outputs.Count).Select(k => !takes[k] && Overflows(k, first))];
            Dictionary<ItemId, double>
                sending = group.ToDictionary(item => item, item => items.GetValueOrDefault(item));
            Dictionary<ItemId, double> groupOffer =
                group.ToDictionary(item => item, item => offer.GetValueOrDefault(item));
            double total = Total(sending);
            double offerTotal = Total(groupOffer);

            double[] mainRoom = [.. Enumerable.Range(0, outputs.Count).Select(k => takes[k] ? room[k] : 0)];
            double[] overRoom = [.. Enumerable.Range(0, outputs.Count).Select(k => overflows[k] ? room[k] : 0)];
            double[] main = Waterfill(total, mainRoom);
            double[] over = Waterfill(total - main.Sum(), overRoom);
            double[] mainSpare = Waterfill(total - main.Sum() - over.Sum(),
                [.. Enumerable.Range(0, outputs.Count).Select(k => takes[k] ? spare[k] : 0)]);
            double[] overSpare = Waterfill(
                total - main.Sum() - over.Sum() - mainSpare.Sum(),
                [.. Enumerable.Range(0, outputs.Count).Select(k => overflows[k] ? spare[k] : 0)]);
            double mainFirm = main.Sum();
            double overFirm = over.Sum();
            double[] mainFirmOf = [.. main];
            double[] overFirmOf = [.. over];
            for (int k = 0; k < outputs.Count; k++)
            {
                main[k] += mainSpare[k];
                over[k] += overSpare[k];
            }

            for (int k = 0; k < outputs.Count; k++)
            {
                if (!takes[k] && !overflows[k])
                {
                    continue;
                }

                double sent = main[k] + over[k];
                double offeredHere = (offering, takes[k]) switch
                {
                    (Offering.TheTurnOfEach, true) => EvenTurn(k, offerTotal, mainRoom),
                    (Offering.TheTurnOfEach, false) => EvenTurn(k, offerTotal - Waterfill(offerTotal, mainRoom).Sum(), overRoom),
                    (_, true) => Math.Max(0, offerTotal - (mainFirm - mainFirmOf[k])),
                    (_, false) => Math.Max(0, offerTotal - mainFirm - (overFirm - overFirmOf[k])),
                };
                foreach (ItemId item in group)
                {
                    if (total > 0)
                    {
                        _flow[outputs[k]][item] = sending[item] * sent / total;
                    }

                    if (offerTotal > 0)
                    {
                        _offered[outputs[k]][item] = groupOffer[item] * offeredHere / offerTotal;
                    }
                }

                double firmSent = Math.Min(sent, room[k]);
                room[k] -= firmSent;
                spare[k] -= sent - firmSent;
            }
        }
    }

    private Dictionary<ItemId, double> OfForm(Dictionary<ItemId, double> items, bool fluid) =>
        items.Where(entry => IsFluid(entry.Key) == fluid).ToDictionary(entry => entry.Key, entry => entry.Value);

    private List<Bottleneck> Bottlenecks()
    {
        List<Bottleneck> bottlenecks = [];
        for (int node = 0; node < _network.Nodes.Count; node++)
        {
            if (_network.Nodes[node] is not FlowConduit { Capacity: < double.PositiveInfinity } conduit)
            {
                continue;
            }

            double flowing = _in[node].Sum(edge => Total(_flow[edge]));
            double offered = _in[node].Sum(edge => Total(_offered[edge]));
            bool fedBySaturated = _in[node].Any(edge =>
                _network.Nodes[_network.Edges[edge].From] is FlowConduit upstream &&
                Saturated(_network.Edges[edge].From, upstream));
            if (flowing >= conduit.Capacity - SteadyState.Tolerance && offered - flowing > SteadyState.Tolerance && !fedBySaturated &&
                HoldsBack(node))
            {
                bottlenecks.Add(new Bottleneck(conduit.Id, conduit.Capacity, flowing, offered - flowing));
            }
        }

        return bottlenecks;
    }

    private bool HoldsBack(int node)
    {
        HashSet<int> seen = [node];
        Queue<int> next = new([node]);
        while (next.TryDequeue(out int current))
        {
            foreach (int from in _in[current].Select(edge => _network.Edges[edge].From).Where(seen.Add))
            {
                switch (_network.Nodes[from])
                {
                    case FlowProvider provider when _out[from].Sum(edge => Total(_flow[edge])) < provider.Offer * SteadyState.RunningFrom:
                    case FlowMachine machine when _machines.TryGetValue(machine.Id, out MachineState? state) && state.Limit == MachineLimit.OutputBlocked:
                        return true;
                    case FlowConduit or FlowSplitter or FlowMerger:
                        next.Enqueue(from);
                        break;
                }
            }
        }

        return false;
    }

    private bool Saturated(int node, FlowConduit conduit) =>
        _in[node].Sum(edge => Total(_flow[edge])) >= conduit.Capacity - SteadyState.Tolerance;

    private List<UnusedSupply> Unused()
    {
        List<UnusedSupply> unused = [];
        for (int node = 0; node < _network.Nodes.Count; node++)
        {
            if (_network.Nodes[node] is FlowProvider provider)
            {
                double delivered = _out[node].Sum(edge => Total(_flow[edge]));
                if (provider.Offer - delivered > SteadyState.Tolerance)
                {
                    unused.Add(new UnusedSupply(provider.Id, provider.Item, provider.Offer, delivered));
                }
            }
        }

        return unused;
    }

    private List<UnknownSupply> Unknown()
    {
        List<UnknownSupply> unknown = [];
        for (int node = 0; node < _network.Nodes.Count; node++)
        {
            if (_network.Nodes[node] is not FlowUnknownSource source)
            {
                continue;
            }

            Dictionary<ItemId, double> delivered = [];
            foreach (int edge in _out[node])
            {
                foreach ((ItemId item, double rate) in _flow[edge].Where(entry => entry.Value > SteadyState.Tolerance))
                {
                    delivered[item] = delivered.GetValueOrDefault(item) + rate;
                }
            }

            if (delivered.Count == 0)
            {
                continue;
            }

            double? minutes = delivered.Keys.All(source.Stock.ContainsKey)
                ? delivered.Min(entry => source.Stock[entry.Key] / entry.Value)
                : null;
            unknown.Add(new UnknownSupply(source.Id, delivered, minutes, minutes >= SteadyState.ConfirmedMinutes - SteadyState.Epsilon));
        }

        return unknown;
    }

    private static double EvenTurn(int output, double total, double[] room) =>
        Waterfill(total, [.. room.Select((cap, k) => k == output ? double.PositiveInfinity : cap)])[output];

    private static double[] Waterfill(double total, double[] caps)
    {
        double[] given = new double[caps.Length];
        HashSet<int> open = [.. Enumerable.Range(0, caps.Length).Where(k => caps[k] > 0)];
        double left = Math.Max(0, total);

        while (open.Count > 0 && left > SteadyState.Epsilon)
        {
            double share = left / open.Count;
            List<int> full = [.. open.Where(k => caps[k] - given[k] <= share)];
            if (full.Count == 0)
            {
                foreach (int k in open)
                {
                    given[k] += share;
                }

                break;
            }

            foreach (int k in full)
            {
                left -= caps[k] - given[k];
                given[k] = caps[k];
                open.Remove(k);
            }
        }

        return given;
    }

    private static double Total(Dictionary<ItemId, double> items) => items.Values.Sum();

    private bool IsFluid(ItemId item) => _network.Fluids.Contains(item);

    private bool CanCarry(int edge, ItemId item) => CanCarry(edge, IsFluid(item));

    private bool CanCarry(int edge, bool fluid) => _carries[edge] switch
    {
        Carries.Solids => !fluid,
        Carries.Fluids => fluid,
        _ => true,
    };

    private Carries CarriesOf(int node) => _network.Nodes[node] switch
    {
        FlowConduit conduit => conduit.Carries,
        FlowSplitter splitter => splitter.Carries,
        FlowMerger merger => merger.Carries,
        FlowUnknownSource source => source.Carries,
        FlowProvider provider => IsFluid(provider.Item) ? Carries.Fluids : Carries.Solids,
        _ => Carries.Anything,
    };

    private static Carries CarriedBetween(Carries from, Carries to) => from == Carries.Anything ? to : from;

    private int[] ForwardOrder()
    {
        int count = _network.Nodes.Count;
        int[] waiting = [.. Enumerable.Range(0, count).Select(node => _in[node].Count)];
        bool[] placed = new bool[count];
        List<int> order = new(count);
        Queue<int> ready = new(Enumerable.Range(0, count).Where(node => waiting[node] == 0));
        int nextUnplaced = 0;

        while (order.Count < count)
        {
            if (ready.Count == 0)
            {
                while (placed[nextUnplaced])
                {
                    nextUnplaced++;
                }

                ready.Enqueue(nextUnplaced);
            }

            int node = ready.Dequeue();
            if (placed[node])
            {
                continue;
            }

            placed[node] = true;
            order.Add(node);
            foreach (int to in _out[node].Select(edge => _network.Edges[edge].To))
            {
                if (--waiting[to] == 0 && !placed[to])
                {
                    ready.Enqueue(to);
                }
            }
        }

        return [.. order];
    }

    private Dictionary<ItemId, double> AskedItems(int node)
    {
        if (_network.Nodes[node] is not FlowUnknownSource source)
        {
            return [];
        }

        Dictionary<ItemId, double> asked = [];

        void Ask(IEnumerable<ItemId> items, double rate, int edge)
        {
            foreach (ItemId item in items.Where(item => CanCarry(edge, item)))
            {
                asked[item] = asked.GetValueOrDefault(item) + rate;
            }
        }

        foreach (int edge in ReachedFrom(node))
        {
            switch (_network.Nodes[_network.Edges[edge].To])
            {
                case FlowMachine machine:
                    foreach ((ItemId item, double rate) in
                             machine.Demand.Where(demand => CanCarry(edge, demand.Key)))
                    {
                        asked[item] = asked.GetValueOrDefault(item) + rate;
                    }

                    break;
                case FlowSink { BurnRate: { } rate, Burns: { Count: > 0 } fuels }:
                    Ask(fuels, rate, edge);
                    break;
                case FlowUnknownSource { BurnRate: { } rate, Burns: { Count: > 0 } fuels }:
                    Ask(fuels, rate, edge);
                    break;
            }
        }

        HashSet<ItemId> supplied = SuppliedBy(source, asked.Keys);
        return asked.Where(entry => supplied.Contains(entry.Key)).ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    private HashSet<ItemId> FuelsFrom(int node, FlowUnknownSource source)
    {
        HashSet<ItemId> wanted = [];
        foreach (int belt in ReachedFrom(node).Select(edge => _network.Edges[edge].To))
        {
            if (_fuelStops.TryGetValue(belt, out FuelStop? stop) && stop.Station != node)
            {
                wanted.UnionWith(FuelsAt(stop, source));
            }
        }

        return SuppliedBy(source, wanted);
    }

    private HashSet<ItemId> FuelsAt(FuelStop stop, FlowUnknownSource source) =>
        [.. (stop.Burns is { Count: > 0 } burns ? burns : HeldBy(source)).Where(fuel => CanCarry(stop.Edge, fuel))];

    private IEnumerable<int> ReachedFrom(int node)
    {
        HashSet<int> seen = [node];
        Queue<int> next = new([node]);
        while (next.TryDequeue(out int current))
        {
            foreach (int edge in _out[current].Where(edge => seen.Add(_network.Edges[edge].To)))
            {
                int to = _network.Edges[edge].To;
                if (_network.Nodes[to] is FlowConduit or FlowSplitter or FlowMerger)
                {
                    next.Enqueue(to);
                }

                yield return edge;
            }
        }
    }

    private static HashSet<ItemId> SuppliedBy(FlowUnknownSource source, IReadOnlyCollection<ItemId> wanted)
    {
        if (source.Cargo is { } cargo)
        {
            return [.. wanted.Where(cargo.Contains)];
        }

        HashSet<ItemId> held = HeldBy(source);
        return held.Overlaps(wanted) ? [.. wanted.Where(held.Contains)] : [.. wanted];
    }

    private static HashSet<ItemId> HeldBy(FlowUnknownSource source) => [.. source.Stock.Where(stock => stock.Value > 0).Select(stock => stock.Key)];
}