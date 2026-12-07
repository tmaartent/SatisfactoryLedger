using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;
using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Domain;

public sealed class FactoryHandovers
{
    private static readonly IComparer<BuildableId> ById = Comparer<BuildableId>.Create((a, b) => string.CompareOrdinal(a.Id, b.Id));

    private readonly Lazy<IReadOnlyList<OutgoingItem>> _outputs;

    private FactoryHandovers(IReadOnlyList<IncomingItem> inputs, Func<IReadOnlyList<OutgoingItem>> outputs)
    {
        Inputs = inputs;
        _outputs = new Lazy<IReadOnlyList<OutgoingItem>>(outputs);
    }

    public IReadOnlyList<IncomingItem> Inputs { get; }

    public IReadOnlyList<OutgoingItem> Outputs => _outputs.Value;

    public static FactoryHandovers Of(
        WorldGraph world,
        FlowReadings readings,
        FactoryMembers members,
        IReadOnlyDictionary<BuildableId, Guid> owners,
        IReadOnlySet<BuildableId> sinks,
        IReadOnlySet<BuildableId> usedUp,
        IReadOnlyDictionary<BuildableId, string> buildingOf) =>
        new(IncomingOf(world, readings, members, owners, sinks, buildingOf), () => OutgoingOf(world, readings, members, owners, sinks, usedUp, buildingOf));

    public static double Leaving(WorldGraph world, FlowReadings readings, FactoryConnection output, ItemId item)
    {
        if (output.Outside is not { } outside)
        {
            return world.Upstream(output.Inside).Sum(feeder => readings.Carries(feeder.Id, item));
        }

        if (world.Find(output.Inside) is Logistics && world.Downstream(output.Inside).Count() == 1)
        {
            return readings.Carries(output.Inside, item);
        }

        return world.Find(outside) is Logistics ? readings.Carries(outside, item) : 0;
    }

    private static List<IncomingItem> IncomingOf(
        WorldGraph world,
        FlowReadings readings,
        FactoryMembers members,
        IReadOnlyDictionary<BuildableId, Guid> owners,
        IReadOnlySet<BuildableId> sinks,
        IReadOnlyDictionary<BuildableId, string> buildingOf)
    {
        Dictionary<ItemId, double> now = [];
        Dictionary<ItemId, List<BuildableId>> startsOf = [];
        Dictionary<ItemId, Dictionary<Source, double>> sources = [];

        Dictionary<(ItemId Item, Source Source), SortedSet<BuildableId>> startMachines = [];

        InputSources inputSources = new(world, readings);
        foreach (FactoryConnection input in members.Inputs)
        {
            BuildableId start = input.Outside ?? input.Inside;
            foreach (ItemId item in input.Items)
            {
                double amount = Arriving(world, readings, members, input, item);
                now[item] = now.GetValueOrDefault(item) + amount;

                startsOf.TryAdd(item, []);
                startsOf[item].Add(world.Find(input.Inside) is Logistics ? input.Inside : start);

                Dictionary<Source, double> from = sources.TryGetValue(item, out var found) ? found : sources[item] = [];
                foreach ((BuildableId source, double perMinute) in inputSources.Of(start, item, amount))
                {
                    Source key = SourceOf(source);
                    from[key] = from.GetValueOrDefault(key) + perMinute;
                    if (key.Kind is InputSourceKind.Factory or InputSourceKind.NoFactory)
                    {
                        (startMachines.TryGetValue((item, key), out SortedSet<BuildableId>? machines) ? machines : startMachines[(item, key)] = new(ById)).Add(source);
                    }
                }
            }
        }

        Dictionary<ItemId, double> atFullSpeed = AtFullSpeed(world, members, now, member => member.Demand, member => member.Production);

        return
        [
            .. now.Keys.OrderBy(item => item.Id, StringComparer.Ordinal)
                .Select(item => new IncomingItem(
                    item,
                    now[item],
                    Math.Max(0, atFullSpeed.GetValueOrDefault(item)),
                    [
                        .. (sources.GetValueOrDefault(item) ?? []).OrderByDescending(entry => entry.Value).Select(entry => new IncomingSource(
                            entry.Key.Kind,
                            entry.Key.Owner,
                            entry.Key.Building,
                            entry.Key.Id,
                            entry.Value,
                            startMachines.TryGetValue((item, entry.Key), out SortedSet<BuildableId>? machines) ? [.. machines] : [])),
                    ],
                    () => CouldBringMore(world, readings, startsOf[item], item, id => Spare(id, item), id => Sunk(id, item)))),
        ];

        Source SourceOf(BuildableId start) => world.Find(start) switch
        {
            Machine or Consumer { IsGenerator: true } when owners.TryGetValue(start, out Guid owner) => new(InputSourceKind.Factory, owner, null, null),
            Machine or Consumer { IsGenerator: true } => new(InputSourceKind.NoFactory, null, null, null),
            Logistics { Kind: LogisticsKind.Belt or LogisticsKind.Lift or LogisticsKind.Pipe or LogisticsKind.PipeNetwork } => new(InputSourceKind.Nowhere, null, null, null),
            _ => new(InputSourceKind.Building, null, buildingOf.GetValueOrDefault(start), start),
        };

        double Sunk(BuildableId id, ItemId item) => sinks.Contains(id) ? readings.Reaching(id, item) : 0;

        double Spare(BuildableId id, ItemId item)
        {
            if (members.Machines.Contains(id))
            {
                return 0;
            }

            return world.Find(id) switch
            {
                Provider { IsStation: true } station => StationSpare(station, item),
                Provider => readings.Spare(id, item),
                null => 0,
                _ => readings.MakesMore(id, item),
            };
        }

        double StationSpare(Provider station, ItemId item)
        {
            double delivered = readings.Delivered(station.Id, item);
            double stock = (double)(station.Stock.GetValueOrDefault(item) + Buffers(station.Id).Sum(buffer => buffer.Stock.GetValueOrDefault(item)));
            return Math.Max(0, (stock / SteadyState.ConfirmedMinutes) - delivered);
        }

        IEnumerable<Logistics> Buffers(BuildableId station)
        {
            HashSet<BuildableId> seen = [station];
            Queue<BuildableId> toVisit = new([station]);
            while (toVisit.TryDequeue(out BuildableId? at))
            {
                foreach (Logistics next in world.Downstream(at).OfType<Logistics>().Where(next => seen.Add(next.Id)))
                {
                    if (next.Kind is LogisticsKind.StorageContainer or LogisticsKind.FluidBuffer)
                    {
                        yield return next;
                    }

                    toVisit.Enqueue(next.Id);
                }
            }
        }
    }

    private static List<OutgoingItem> OutgoingOf(
        WorldGraph world,
        FlowReadings readings,
        FactoryMembers members,
        IReadOnlyDictionary<BuildableId, Guid> owners,
        IReadOnlySet<BuildableId> sinks,
        IReadOnlySet<BuildableId> usedUp,
        IReadOnlyDictionary<BuildableId, string> buildingOf)
    {
        Dictionary<ItemId, double> now = [];
        Dictionary<ItemId, List<BuildableId>> startsOf = [];
        foreach (FactoryConnection output in members.Outputs)
        {
            foreach (ItemId item in output.Items)
            {
                now[item] = now.GetValueOrDefault(item) + Leaving(world, readings, output, item);
                startsOf.TryAdd(item, []);
                startsOf[item].Add(output.Outside ?? output.Inside);
            }
        }

        Dictionary<ItemId, Dictionary<Destination, double>> destinations = [];
        Dictionary<ItemId, double> brings = [];
        foreach ((BuildableId end, ItemId item, double perMinute) in Ends(world, readings, members))
        {
            Dictionary<Destination, double> to = destinations.TryGetValue(item, out var found) ? found : destinations[item] = [];
            Destination key = DestinationOf(end);
            to[key] = to.GetValueOrDefault(key) + perMinute;

            if (world.Find(end) is { } receiver && receiver.DemandOf(item) > Rate.Zero)
            {
                brings[item] = brings.GetValueOrDefault(item) + perMinute;
            }
        }

        Dictionary<ItemId, double> atFullSpeed = AtFullSpeed(world, members, now, member => member.Production, member => member.Demand);

        Dictionary<ItemId, double> cannotLeave = [];
        foreach (Buildable producer in members.Producers.Select(id => world.Find(id)).OfType<Buildable>())
        {
            if (readings.Machine(producer.Id) is not { Limit: MachineLimit.OutputBlocked })
            {
                continue;
            }

            foreach (ItemId item in producer.Production.Keys.Where(now.ContainsKey))
            {
                cannotLeave[item] = cannotLeave.GetValueOrDefault(item) + readings.MakesMore(producer.Id, item);
            }
        }

        return
        [
            .. now.Keys.OrderBy(item => item.Id, StringComparer.Ordinal).Select(item =>
            {
                Dictionary<Destination, double> to = destinations.GetValueOrDefault(item) ?? [];
                List<Buildable> receivers = [.. Receivers(world, startsOf[item])];
                double need = receivers.Aggregate(Rate.Zero, (sum, receiver) => sum + receiver.DemandOf(item)).ToDouble();
                double get = receivers.Where(receiver => receiver.DemandOf(item) > Rate.Zero).Sum(receiver => readings.Into(receiver.Id, item));
                return new OutgoingItem(
                    item,
                    now[item],
                    Math.Max(0, atFullSpeed.GetValueOrDefault(item)),
                    need,
                    Math.Max(0, get - brings.GetValueOrDefault(item)),
                    Math.Max(0, need - get),
                    to.Where(entry => entry.Key.Kind == OutputDestinationKind.Sink).Sum(entry => entry.Value),
                    cannotLeave.GetValueOrDefault(item),
                    [
                        .. to.OrderByDescending(entry => entry.Value)
                            .Select(entry => new OutgoingDestination(entry.Key.Kind, entry.Key.Owner, entry.Key.Building, entry.Value)),
                    ]);
            }),
        ];

        Destination DestinationOf(BuildableId end) => world.Find(end) switch
        {
            Machine or Consumer { IsGenerator: true } when owners.TryGetValue(end, out Guid owner) => new(OutputDestinationKind.Factory, owner, null),
            Machine or Consumer { IsGenerator: true } => new(OutputDestinationKind.NoFactory, null, null),
            Consumer when sinks.Contains(end) => new(OutputDestinationKind.Sink, null, null),
            Consumer when usedUp.Contains(end) => new(OutputDestinationKind.Consumer, null, buildingOf.GetValueOrDefault(end)),
            Logistics { Kind: LogisticsKind.Belt or LogisticsKind.Lift or LogisticsKind.Pipe or LogisticsKind.PipeNetwork } => new(OutputDestinationKind.Nowhere, null, null),
            _ => new(OutputDestinationKind.Storage, null, null),
        };
    }

    private static Dictionary<ItemId, double> AtFullSpeed(
        WorldGraph world,
        FactoryMembers members,
        Dictionary<ItemId, double> crossing,
        Func<Buildable, IReadOnlyDictionary<ItemId, Rate>> adding,
        Func<Buildable, IReadOnlyDictionary<ItemId, Rate>> takingOff)
    {
        Dictionary<ItemId, double> net = [];
        foreach (Buildable member in members.Machines.Select(id => world.Find(id)).OfType<Buildable>())
        {
            foreach ((ItemId item, Rate rate) in adding(member).Where(entry => crossing.ContainsKey(entry.Key)))
            {
                net[item] = net.GetValueOrDefault(item) + rate.ToDouble();
            }

            foreach ((ItemId item, Rate rate) in takingOff(member).Where(entry => crossing.ContainsKey(entry.Key)))
            {
                net[item] = net.GetValueOrDefault(item) - rate.ToDouble();
            }
        }

        return net;
    }

    private static IEnumerable<Buildable> Receivers(WorldGraph world, IEnumerable<BuildableId> from)
    {
        HashSet<BuildableId> seen = [.. from];
        Queue<BuildableId> next = new(seen);
        while (next.TryDequeue(out BuildableId? at))
        {
            Buildable? buildable = world.Find(at);
            if (buildable is not Logistics)
            {
                if (buildable is not null)
                {
                    yield return buildable;
                }

                continue;
            }

            foreach (Buildable onwards in world.Downstream(at).Where(onwards => seen.Add(onwards.Id)))
            {
                next.Enqueue(onwards.Id);
            }
        }
    }

    public static IEnumerable<(BuildableId End, ItemId Item, double PerMinute)> Ends(WorldGraph world, FlowReadings readings, FactoryMembers members)
    {
        foreach (FactoryConnection output in members.Outputs)
        {
            BuildableId start = output.Outside ?? output.Inside;
            foreach (ItemId item in output.Items)
            {
                foreach ((BuildableId end, double perMinute) in OutputDestinations.Of(world, start, item, Leaving(world, readings, output, item), readings))
                {
                    yield return (end, item, perMinute);
                }
            }
        }
    }

    public static double Arriving(WorldGraph world, FlowReadings readings, FactoryMembers members, FactoryConnection input, ItemId item)
    {
        if (input.Outside is not { } outside)
        {
            return world.Downstream(input.Inside).Sum(next => readings.Carries(next.Id, item));
        }

        if (world.Find(input.Inside) is Logistics && world.Upstream(input.Inside).Count() == 1)
        {
            return readings.Carries(input.Inside, item);
        }

        if (world.Find(outside) is Logistics && world.Downstream(outside).Count() == 1)
        {
            return readings.Carries(outside, item);
        }

        return readings.Takes(input.Inside, item) / members.Inputs.Count(other => other.Inside == input.Inside && other.Items.Contains(item));
    }

    private static double CouldBringMore(
        WorldGraph world,
        FlowReadings readings,
        IEnumerable<BuildableId> to,
        ItemId item,
        Func<BuildableId, double> spare,
        Func<BuildableId, double> sunk)
    {
        List<BuildableId> starts = [.. to.Distinct()];
        List<BuildableId> nodes = [];
        Dictionary<BuildableId, int> index = [];
        HashSet<BuildableId> line = [];
        Queue<BuildableId> toVisit = new(starts);
        while (toVisit.TryDequeue(out BuildableId? at))
        {
            if (Add(at))
            {
                line.Add(at);
                if (IsPassedThrough(at))
                {
                    foreach (Buildable from in world.Upstream(at))
                    {
                        toVisit.Enqueue(from.Id);
                    }
                }
            }
        }

        Queue<BuildableId> branches = new(line.Where(IsPassedThrough).SelectMany(at => world.Downstream(at)).Select(next => next.Id).Where(next => !line.Contains(next)));
        while (branches.TryDequeue(out BuildableId? at))
        {
            if (Add(at) && world.Find(at) is Logistics)
            {
                foreach (Buildable next in world.Downstream(at))
                {
                    branches.Enqueue(next.Id);
                }
            }
        }

        var flow = new MaximumFlow((nodes.Count * 2) + 2);
        int source = nodes.Count * 2;
        int sink = source + 1;
        foreach (BuildableId node in nodes)
        {
            if (line.Contains(node) && !IsPassedThrough(node))
            {
                flow.Add(source, Out(node), Math.Max(0, spare(node)));
                continue;
            }

            if (world.Find(node) is Logistics)
            {
                flow.Add(In(node), Out(node), Math.Max(0, readings.Room(node)), line.Contains(node) ? 0 : Math.Max(0, readings.Carries(node, item)));
            }
            else
            {
                flow.Add(source, In(node), Math.Max(0, sunk(node)));
            }

            foreach (Buildable from in world.Upstream(node).Where(from => index.ContainsKey(from.Id)))
            {
                flow.Add(Out(from.Id), In(node), double.PositiveInfinity, line.Contains(node) ? 0 : double.PositiveInfinity);
            }
        }

        foreach (BuildableId start in starts)
        {
            flow.Add(Out(start), sink, double.PositiveInfinity);
        }

        return flow.From(source, sink);

        bool Add(BuildableId id)
        {
            if (index.ContainsKey(id))
            {
                return false;
            }

            index[id] = nodes.Count;
            nodes.Add(id);
            return true;
        }

        int In(BuildableId id) => 2 * index[id];

        int Out(BuildableId id) => (2 * index[id]) + 1;

        bool IsPassedThrough(BuildableId id) => world.Find(id) is Logistics && world.Upstream(id).Any();
    }

    private readonly record struct Source(InputSourceKind Kind, Guid? Owner, string? Building, BuildableId? Id);

    private readonly record struct Destination(OutputDestinationKind Kind, Guid? Owner, string? Building);

    private sealed class MaximumFlow(int points)
    {
        private readonly List<double> _capacity = [];
        private readonly List<int>[] _out = [.. Enumerable.Range(0, points).Select(_ => new List<int>())];
        private readonly List<int> _to = [];

        public void Add(int from, int to, double capacity, double back = 0)
        {
            _out[from].Add(_to.Count);
            _to.Add(to);
            _capacity.Add(capacity);
            _out[to].Add(_to.Count);
            _to.Add(from);
            _capacity.Add(back);
        }

        public double From(int source, int sink)
        {
            double total = 0;
            while (true)
            {
                int[] via = Enumerable.Repeat(-1, _out.Length).ToArray();
                Queue<int> queue = new([source]);
                via[source] = -2;
                while (queue.TryDequeue(out int at) && via[sink] == -1)
                {
                    foreach (int edge in _out[at].Where(edge => _capacity[edge] > 1e-9 && via[_to[edge]] == -1))
                    {
                        via[_to[edge]] = edge;
                        queue.Enqueue(_to[edge]);
                    }
                }

                if (via[sink] == -1)
                {
                    return total;
                }

                double bottleneck = double.PositiveInfinity;
                for (int at = sink; at != source; at = _to[via[at] ^ 1])
                {
                    bottleneck = Math.Min(bottleneck, _capacity[via[at]]);
                }

                if (double.IsPositiveInfinity(bottleneck))
                {
                    return double.PositiveInfinity;
                }

                for (int at = sink; at != source; at = _to[via[at] ^ 1])
                {
                    _capacity[via[at]] -= bottleneck;
                    _capacity[via[at] ^ 1] += bottleneck;
                }

                total += bottleneck;
            }
        }
    }
}
