using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed class FactoryDefinition
{
    public FactoryDefinition(IEnumerable<BuildableId> machines)
    {
        Machines = machines.ToHashSet();
        if (Machines.Count == 0)
        {
            throw new ArgumentException("A factory has at least one machine", nameof(machines));
        }
    }

    public IReadOnlySet<BuildableId> Machines { get; }

    public bool IsTraceableIn(WorldGraph world) => Machines.Any(id => CanBeChosen(world.Find(id)));

    private static bool CanBeChosen(Buildable? buildable) => buildable is Machine or Consumer { IsGenerator: true };

    public FactoryMembers TraceMembers(WorldGraph world, IReadOnlySet<ItemId> fluids)
    {
        HashSet<BuildableId> machines = Machines.Where(id => CanBeChosen(world.Find(id))).ToHashSet();
        HashSet<BuildableId> logistics = OwnedLogistics(world, machines);
        var factory = new Trace(world, fluids, machines, logistics);

        List<FactoryConnection> outputs = factory.Outputs();
        List<FactoryConnection> inputs = factory.Inputs();
        return new FactoryMembers(
            machines,
            logistics,
            outputs,
            inputs,
            factory.Suppliers(inputs),
            outputs.SelectMany(output => factory.MachinesReaching(output.Inside)).ToHashSet());
    }

    public IReadOnlySet<BuildableId> ConnectedIn(WorldGraph world)
    {
        HashSet<BuildableId> machines = Machines.Where(id => CanBeChosen(world.Find(id))).ToHashSet();
        HashSet<BuildableId> connected = [.. machines];
        Queue<BuildableId> toVisit = new(machines);
        while (toVisit.TryDequeue(out BuildableId? current))
        {
            foreach (Buildable next in Neighbours(world, current).Where(next => next is not Machine && connected.Add(next.Id)))
            {
                if (next is Logistics)
                {
                    toVisit.Enqueue(next.Id);
                }
            }
        }

        return connected;
    }

    public IReadOnlySet<BuildableId> SuppliesIn(WorldGraph world)
    {
        HashSet<BuildableId> machines = Machines.Where(id => CanBeChosen(world.Find(id))).ToHashSet();

        HashSet<BuildableId> upstream = [.. machines];
        List<BuildableId> sources = [];
        Queue<BuildableId> toVisit = new(machines);
        while (toVisit.TryDequeue(out BuildableId? current))
        {
            foreach (Buildable next in world.Upstream(current).Where(next => upstream.Add(next.Id)))
            {
                if (next is Logistics)
                {
                    toVisit.Enqueue(next.Id);
                }
                else
                {
                    sources.Add(next.Id);
                }
            }
        }

        HashSet<BuildableId> supplies = [.. sources];
        Queue<BuildableId> down = new(sources);
        while (down.TryDequeue(out BuildableId? current))
        {
            foreach (Buildable next in world.Downstream(current)
                .Where(next => next is Logistics && upstream.Contains(next.Id) && supplies.Add(next.Id)))
            {
                down.Enqueue(next.Id);
            }
        }

        return supplies;
    }

    private static HashSet<BuildableId> OwnedLogistics(WorldGraph world, HashSet<BuildableId> machines)
    {
        HashSet<BuildableId> owned = [];
        HashSet<BuildableId> seen = [];
        foreach (Buildable start in machines.SelectMany(id => Neighbours(world, id)).OfType<Logistics>())
        {
            if (!seen.Add(start.Id))
            {
                continue;
            }

            List<BuildableId> line = [start.Id];
            bool onlyOurs = true;
            Queue<BuildableId> toVisit = new([start.Id]);
            while (toVisit.TryDequeue(out BuildableId? current))
            {
                foreach (Buildable next in Neighbours(world, current))
                {
                    if (next is Logistics && seen.Add(next.Id))
                    {
                        line.Add(next.Id);
                        toVisit.Enqueue(next.Id);
                    }
                    else if (next is Machine && !machines.Contains(next.Id))
                    {
                        onlyOurs = false;
                    }
                }
            }

            if (onlyOurs)
            {
                owned.UnionWith(line);
            }
        }

        return owned;
    }

    private static IEnumerable<Buildable> Neighbours(WorldGraph world, BuildableId id) =>
        world.Upstream(id).Concat(world.Downstream(id));

    private sealed class Trace(WorldGraph world, IReadOnlySet<ItemId> fluids, HashSet<BuildableId> machines, HashSet<BuildableId> logistics)
    {
        private bool IsMember(BuildableId id) => machines.Contains(id) || logistics.Contains(id);

        private IEnumerable<BuildableId> Members => machines.Concat(logistics);

        public List<FactoryConnection> Outputs() =>
        [
            .. Members
                .SelectMany(inside => Across(world.Downstream(inside), inside))
                .Distinct()
                .Select(handover => Carried(handover, Made(handover.Inside)))
                .OfType<FactoryConnection>(),
        ];

        public List<FactoryConnection> Inputs() =>
        [
            .. Members
                .SelectMany(inside => Across(world.Upstream(inside), inside))
                .Distinct()
                .Select(handover => Carried(handover, Asked(handover.Inside)))
                .OfType<FactoryConnection>(),
        ];

        private FactoryConnection? Carried((BuildableId Inside, BuildableId? Outside) handover, List<ItemId> items)
        {
            Logistics? line = world.Find(handover.Inside) as Logistics
                ?? (handover.Outside is { } outside ? world.Find(outside) as Logistics : null);
            List<ItemId> carried = line is null ? items : [.. items.Where(item => fluids.Contains(item) == line.CarriesFluids)];
            return items.Count > 0 && carried.Count == 0 ? null : new FactoryConnection(handover.Inside, handover.Outside, carried);
        }

        public HashSet<BuildableId> Suppliers(IEnumerable<FactoryConnection> inputs)
        {
            HashSet<BuildableId> suppliers = [];
            HashSet<BuildableId> seen = [];
            Queue<BuildableId> toVisit = new(inputs.Select(input => input.Outside ?? input.Inside));
            while (toVisit.TryDequeue(out BuildableId? current))
            {
                if (!seen.Add(current))
                {
                    continue;
                }

                switch (world.Find(current))
                {
                    case Provider:
                    case Logistics { Kind: LogisticsKind.StorageContainer or LogisticsKind.FluidBuffer } when !world.Upstream(current).Any():
                        suppliers.Add(current);
                        break;
                    case Logistics:
                        foreach (Buildable upstream in world.Upstream(current))
                        {
                            toVisit.Enqueue(upstream.Id);
                        }

                        break;
                }
            }

            return suppliers;
        }

        public HashSet<BuildableId> MachinesReaching(BuildableId member) => Reach(member, world.Upstream);

        private IEnumerable<(BuildableId Inside, BuildableId? Outside)> Across(IEnumerable<Buildable> neighbours, BuildableId inside)
        {
            List<Buildable> all = neighbours.ToList();
            if (all.Count == 0 && logistics.Contains(inside)
                && world.Find(inside) is Logistics { Kind: LogisticsKind.StorageContainer or LogisticsKind.FluidBuffer })
            {
                yield return (inside, null);
            }

            foreach (Buildable outside in all.Where(neighbour => !IsMember(neighbour.Id)))
            {
                yield return (inside, outside.Id);
            }
        }

        private List<ItemId> Made(BuildableId member) => Ordered(MachinesReaching(member).SelectMany(Produces));

        private List<ItemId> Asked(BuildableId member) => Ordered(Reach(member, world.Downstream).SelectMany(id =>
        {
            HashSet<ItemId> fromInside = Reach(id, world.Upstream, startsAtMachine: false)
                .SelectMany(Produces)
                .ToHashSet();
            return Consumes(id).Where(item => !fromInside.Contains(item));
        }));

        private HashSet<BuildableId> Reach(
            BuildableId member, Func<BuildableId, IEnumerable<Buildable>> step, bool startsAtMachine = true)
        {
            if (startsAtMachine && machines.Contains(member))
            {
                return [member];
            }

            HashSet<BuildableId> reached = [];
            HashSet<BuildableId> seen = [member];
            Queue<BuildableId> toVisit = new([member]);
            while (toVisit.TryDequeue(out BuildableId? current))
            {
                foreach (Buildable next in step(current).Where(next => seen.Add(next.Id)))
                {
                    if (machines.Contains(next.Id))
                    {
                        reached.Add(next.Id);
                    }
                    else if (logistics.Contains(next.Id))
                    {
                        toVisit.Enqueue(next.Id);
                    }
                }
            }

            return reached;
        }

        private IEnumerable<ItemId> Produces(BuildableId id) => world.Find(id) is { } member ? member.Produces : [];

        private IEnumerable<ItemId> Consumes(BuildableId id) => world.Find(id) is { } member ? member.Consumes : [];

        private static List<ItemId> Ordered(IEnumerable<ItemId> items) =>
            items.Distinct().OrderBy(item => item.Id, StringComparer.Ordinal).ToList();
    }
}
