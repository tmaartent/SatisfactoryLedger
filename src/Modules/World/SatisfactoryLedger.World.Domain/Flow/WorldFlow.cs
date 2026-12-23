using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Flow;

public static class WorldFlow
{
    public static FlowNetwork From(WorldGraph world, IEnumerable<ItemId> fluids)
    {
        ArgumentNullException.ThrowIfNull(world);

        Dictionary<BuildableId, IReadOnlySet<ItemId>> cargo = CargoOfEmptyStations(world);
        return new FlowNetwork(world.Buildables.Select(buildable => NodeOf(buildable, world, cargo)), world.Connections, fluids);
    }

    private static Dictionary<BuildableId, IReadOnlySet<ItemId>> CargoOfEmptyStations(WorldGraph world)
    {
        List<Provider> stations = [.. world.Buildables.OfType<Provider>().Where(provider => provider is { IsStation: true, Offer: null })];
        Dictionary<BuildableId, HashSet<BuildableId>> lines = stations.ToDictionary(station => station.Id, station => LineOf(station.Id, world));
        Dictionary<BuildableId, IReadOnlySet<ItemId>> cargo = [];
        foreach (Provider empty in stations.Where(station => !station.Stock.Values.Any(count => count > 0)))
        {
            HashSet<ItemId> carried =
            [
                .. stations.Where(other => other.Id != empty.Id && lines[other.Id].Overlaps(lines[empty.Id]))
                    .SelectMany(other => other.Stock.Where(entry => entry.Value > 0).Select(entry => entry.Key)),
            ];
            if (carried.Count == 0)
            {
                carried = [.. lines[empty.Id].Select(world.Find).OfType<Logistics>()
                    .SelectMany(logistics => logistics.Carrying.Where(entry => entry.Value > 0).Select(entry => entry.Key))];
            }

            if (carried.Count > 0)
            {
                cargo[empty.Id] = carried;
            }
        }

        return cargo;
    }

    private static HashSet<BuildableId> LineOf(BuildableId id, WorldGraph world)
    {
        HashSet<BuildableId> line = [];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (Logistics logistics in world.Downstream(current).OfType<Logistics>().Where(logistics => line.Add(logistics.Id)))
            {
                queue.Enqueue(logistics.Id);
            }
        }

        return line;
    }

    private static double? MostFuel(FuelBurn burn) => burn switch
    {
        FuelBurn.Known known => known.PerMinute.ToDouble(),
        FuelBurn.NoOneRefuels => 0,
        _ => null,
    };

    private static FlowNode NodeOf(Buildable buildable, WorldGraph world, Dictionary<BuildableId, IReadOnlySet<ItemId>> cargo) => buildable switch
    {
        Machine machine => new FlowMachine(
            machine.Id, PerMinute(machine.Demand), PerMinute(machine.Production), Stocked(machine.Demand, machine.InputStock),
            machine.Leaving is { Count: > 0 } leaving ? leaving : null),
        Provider { Offer: { } offer } provider => new FlowProvider(provider.Id, offer.Item, offer.PerMinute.ToDouble()),
        Provider provider => new FlowUnknownSource(
            provider.Id, Count(provider.Stock), Carries.Anything, provider.Burns, MostFuel(provider.FuelBurn), provider.Inventory, cargo.GetValueOrDefault(provider.Id)) { FuelBelt = provider.FuelBelt },
        Consumer { BurnsKnownFuel: true } generator => new FlowMachine(
            generator.Id, PerMinute(generator.Demand), PerMinute(generator.Production), Stocked(generator.Demand, generator.InputStock)),
        Consumer consumer => new FlowSink(consumer.Id, consumer.Burns, consumer.TakesLeftoversOnly, MostFuel(consumer.FuelBurn), Evidenced(consumer.Inventory, consumer.Id, world))
        {
            FuelBelt = consumer.FuelBelt,
        },
        Logistics { Kind: LogisticsKind.Splitter or LogisticsKind.PipeJunction or LogisticsKind.PipeNetwork } splitter =>
            new FlowSplitter(splitter.Id, CarriesOf(splitter), splitter.SortRules),
        Logistics { Kind: LogisticsKind.Merger } merger => new FlowMerger(merger.Id, CarriesOf(merger), merger.InputPriorities),
        Logistics { Kind: LogisticsKind.StorageContainer or LogisticsKind.FluidBuffer } container => Container(container, world),
        Logistics conduit => new FlowConduit(conduit.Id, conduit.Capacity?.ToDouble() ?? double.PositiveInfinity, CarriesOf(conduit)),
        _ => throw new ArgumentException($"{buildable} is not a kind of buildable the flow analysis knows", nameof(buildable)),
    };

    private static FlowNode Container(Logistics container, WorldGraph world)
    {
        if (!world.Downstream(container.Id).Any())
        {
            return new FlowSink(container.Id, Inventory: Evidenced(container.Inventory, container.Id, world));
        }

        return world.Upstream(container.Id).Any()
            ? new FlowConduit(container.Id, double.PositiveInfinity, CarriesOf(container))
            : new FlowUnknownSource(container.Id, Count(container.Stock), CarriesOf(container));
    }

    private static Inventory? Evidenced(Inventory? inventory, BuildableId id, WorldGraph world)
    {
        if (inventory is null)
        {
            return null;
        }

        Dictionary<ItemId, double> arriving = [];
        foreach (Machine machine in FeedingMachines(id, world))
        {
            foreach ((ItemId item, Rate makes) in machine.Production.Where(product =>
                         inventory.StackSizes.GetValueOrDefault(product.Key) is > 0 and var stackSize && machine.ShowsLeaving(product.Key, stackSize)))
            {
                arriving[item] = arriving.GetValueOrDefault(item) + makes.ToDouble() / Math.Max(1, EndsOf(machine.Id, world));
            }
        }

        return arriving.Count == 0 ? inventory : inventory with { Arriving = arriving };
    }

    private static int EndsOf(BuildableId id, WorldGraph world)
    {
        int ends = 0;
        HashSet<BuildableId> visited = [id];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (Buildable downstream in world.Downstream(current).Where(downstream => visited.Add(downstream.Id)))
            {
                if (downstream is Logistics && world.Downstream(downstream.Id).Any())
                {
                    queue.Enqueue(downstream.Id);
                }
                else
                {
                    ends++;
                }
            }
        }

        return ends;
    }

    private static List<Machine> FeedingMachines(BuildableId id, WorldGraph world)
    {
        List<Machine> machines = [];
        HashSet<BuildableId> visited = [id];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (Buildable upstream in world.Upstream(current).Where(upstream => visited.Add(upstream.Id)))
            {
                switch (upstream)
                {
                    case Machine machine:
                        machines.Add(machine);
                        break;
                    case Logistics:
                        queue.Enqueue(upstream.Id);
                        break;
                }
            }
        }

        return machines;
    }

    private static Carries CarriesOf(Logistics logistics) => logistics.CarriesFluids ? Carries.Fluids : Carries.Solids;

    private static HashSet<ItemId> Stocked(IReadOnlyDictionary<ItemId, Rate> demand, IReadOnlyDictionary<ItemId, decimal> stock) =>
    [
        .. demand.Where(input => input.Value > Rate.Zero
                && stock.TryGetValue(input.Key, out decimal held)
                && (double)held >= input.Value.ToDouble() * SteadyState.ConfirmedMinutes)
            .Select(input => input.Key),
    ];

    private static Dictionary<ItemId, double> Count(IReadOnlyDictionary<ItemId, decimal> stock) =>
        stock.ToDictionary(entry => entry.Key, entry => (double)entry.Value);

    private static Dictionary<ItemId, double> PerMinute(IReadOnlyDictionary<ItemId, Rate> rates) =>
        rates.ToDictionary(rate => rate.Key, rate => rate.Value.ToDouble());
}
