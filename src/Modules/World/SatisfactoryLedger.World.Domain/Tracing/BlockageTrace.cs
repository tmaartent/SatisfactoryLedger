using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Tracing;

public static class BlockageTrace
{
    public static IReadOnlyList<TraceStart> From(
        WorldGraph world, FlowReadings readings, IReadOnlyCollection<BuildableId> machines, IReadOnlyCollection<TransportTier>? tiers = null)
    {
        tiers ??= [];
        var starts = new TraceStarts();
        HashSet<(BuildableId, ItemId)> followed = [];
        List<(BuildableId Id, MachineReading Reading)> blocked =
        [
            .. machines.Select(id => (id, readings.Machine(id))).Where(m => m.Item2?.Limit == MachineLimit.OutputBlocked).Select(m => (m.id, m.Item2!)),
        ];
        foreach (ItemId item in blocked.SelectMany(m => m.Reading.BlockedOn.Keys).Distinct())
        {
            List<BuildableId> group = [.. blocked.Where(m => m.Reading.BlockedOn.ContainsKey(item)).Select(m => m.Id)];
            bool fresh = group.Exists(id => !followed.Contains((id, item)));
            int found = starts.Found;
            Follow(group, item, []);
            if (fresh && starts.Found == found)
            {
                starts.Add(new TraceStart(TraceCause.Unclear, item, group, [new TraceStep(group, item, group.Sum(id => CannotLeave(id, item)))], 0));
            }
        }

        return starts.All;

        void Follow(List<BuildableId> group, ItemId item, IReadOnlyList<TraceStep> path)
        {
            group = [.. group.Where(id => followed.Add((id, item)))];
            if (group.Count == 0)
            {
                return;
            }

            IReadOnlyList<TraceStep> here = [.. path, new TraceStep(group, item, group.Sum(id => CannotLeave(id, item)))];
            if (here.Count > TraceStarts.MostSteps)
            {
                starts.Add(new TraceStart(TraceCause.Unclear, item, group, here, 0));
                return;
            }

            DownstreamLine line = DownstreamLine.Of(world, readings, group, item);
            foreach (BuildableId belt in line.FullBelts)
            {
                starts.Add(TraceStarts.Bottleneck(world, readings, belt, item, here, tiers));
            }

            if (line.FullStores.Count > 0)
            {
                starts.Add(new TraceStart(TraceCause.StorageFull, item, line.FullStores, here, 0));
            }

            if (line.Nowhere.Count > 0)
            {
                starts.Add(new TraceStart(TraceCause.NowhereToGo, item, line.Nowhere, here, 0));
            }

            foreach (IGrouping<TraceCause, (BuildableId Id, TraceCause Cause)> unrefuelled in line.NoOneRefuels.GroupBy(station => station.Cause))
            {
                starts.Add(new TraceStart(unrefuelled.Key, item, [.. unrefuelled.Select(station => station.Id)], here, 0));
            }

            List<BuildableId> fullSpeed = [];
            Dictionary<ItemId, List<BuildableId>> blockedConsumers = [];
            foreach (BuildableId consumer in line.Consumers)
            {
                MachineReading? reading = readings.Machine(consumer);
                switch (reading?.Limit)
                {
                    case MachineLimit.NoRecipe:
                        starts.Add(new TraceStart(TraceCause.NoRecipe, item, [consumer], here, 0));
                        break;
                    case MachineLimit.OutputBlocked:
                        foreach (ItemId product in reading.BlockedOn.Keys)
                        {
                            (blockedConsumers.TryGetValue(product, out List<BuildableId>? consumers) ? consumers : blockedConsumers[product] = []).Add(consumer);
                        }

                        break;
                    case MachineLimit.Starved:
                        starts.Add(new TraceStart(TraceCause.ConsumerStarved, item, [consumer], here, world.Find(consumer)!.DemandOf(item).ToDouble()) { ShortOf = reading.StarvedOf });
                        break;
                    default:
                        fullSpeed.Add(consumer);
                        break;
                }
            }

            foreach ((ItemId product, List<BuildableId> consumers) in blockedConsumers)
            {
                Follow(consumers, product, here);
            }

            if (fullSpeed.Count == 0)
            {
                return;
            }

            HashSet<BuildableId> asked = [.. group];
            Dictionary<BuildableId, double> others = [];
            foreach (BuildableId consumer in fullSpeed)
            {
                foreach (Buildable from in world.Upstream(consumer).Where(from => from is Logistics))
                {
                    double arriving = readings.Into(from.Id, item);
                    foreach ((BuildableId start, double perMinute) in InputSources.Of(world, from.Id, item, arriving, readings))
                    {
                        if (!asked.Contains(start))
                        {
                            others[start] = others.GetValueOrDefault(start) + perMinute;
                        }
                    }
                }
            }

            double taken = fullSpeed.Sum(id => world.Find(id)!.DemandOf(item).ToDouble());
            starts.Add(TraceStarts.Matters(others.Values.Sum(), taken)
                ? new TraceStart(TraceCause.SuppliedByOthers, item, fullSpeed, here, taken) { Others = TraceStarts.Rounded(others) }
                : new TraceStart(TraceCause.TooFewConsumers, item, fullSpeed, here, taken));
        }

        double CannotLeave(BuildableId id, ItemId item) =>
            world.Find(id) is { } blocked && readings.Machine(id) is { } reading
                ? Math.Round(blocked.ProductionOf(item).ToDouble() * (1 - reading.BlockedOn.GetValueOrDefault(item, 1)), 6)
                : 0;
    }

    private sealed class DownstreamLine
    {
        private readonly WorldGraph _world;
        private readonly FlowReadings _readings;
        private readonly ItemId _item;
        private readonly HashSet<BuildableId> _walked;

        private DownstreamLine(WorldGraph world, FlowReadings readings, ItemId item, IEnumerable<BuildableId> machines)
        {
            _world = world;
            _readings = readings;
            _item = item;
            _walked = [.. machines];
        }

        public List<BuildableId> Consumers { get; } = [];

        public List<BuildableId> FullBelts { get; } = [];

        public List<BuildableId> FullStores { get; } = [];

        public List<BuildableId> Nowhere { get; } = [];

        public List<(BuildableId Id, TraceCause Cause)> NoOneRefuels { get; } = [];

        public static DownstreamLine Of(WorldGraph world, FlowReadings readings, IReadOnlyList<BuildableId> machines, ItemId item)
        {
            var line = new DownstreamLine(world, readings, item, machines);
            foreach (BuildableId machine in machines)
            {
                bool oneProduct = world.Find(machine) is not Machine { Produces.Count: > 1 };
                List<Buildable> lines = [.. world.Downstream(machine).Where(next => oneProduct || line.Carries(next))];
                if (lines.Count == 0)
                {
                    line.Nowhere.Add(machine);
                }

                foreach (Buildable next in lines)
                {
                    line.Walk(next.Id);
                }
            }

            return line;
        }

        private static TraceCause CauseOf(FuelBurn.NoOneRefuels nobody) =>
            nobody is FuelBurn.NoOneRefuels.NoVehicleRefuels ? TraceCause.NoVehicleRefuels : TraceCause.NoDroneRefuels;

        private bool Carries(Buildable buildable) =>
            _readings.Into(buildable.Id, _item) > 0 || (buildable is Logistics logistics && logistics.Carrying.ContainsKey(_item));

        private bool Walk(BuildableId id)
        {
            if (!_walked.Add(id))
            {
                return false;
            }

            switch (_world.Find(id))
            {
                case Logistics logistics:
                    List<Buildable> downstream = [.. _world.Downstream(id)];
                    if (downstream.Count == 0)
                    {
                        if (logistics.Kind is LogisticsKind.StorageContainer or LogisticsKind.FluidBuffer)
                        {
                            return Store(logistics.Inventory);
                        }

                        Nowhere.Add(id);
                        return true;
                    }

                    (int consumers, int belts, int stores, int nowhere, int idle) = (Consumers.Count, FullBelts.Count, FullStores.Count, Nowhere.Count, NoOneRefuels.Count);
                    bool goes = false;
                    foreach (Buildable next in downstream)
                    {
                        goes |= Walk(next.Id);
                    }

                    if (goes && _readings.IsBottleneck(id))
                    {
                        Consumers.RemoveRange(consumers, Consumers.Count - consumers);
                        FullBelts.RemoveRange(belts, FullBelts.Count - belts);
                        FullStores.RemoveRange(stores, FullStores.Count - stores);
                        Nowhere.RemoveRange(nowhere, Nowhere.Count - nowhere);
                        NoOneRefuels.RemoveRange(idle, NoOneRefuels.Count - idle);
                        FullBelts.Add(id);
                    }

                    return goes;
                case Consumer { FuelBurn: FuelBurn.NoOneRefuels nobody } port when port.Burns.Contains(_item):
                    NoOneRefuels.Add((id, CauseOf(nobody)));
                    return true;
                case Provider { FuelBurn: FuelBurn.NoOneRefuels nobody } port when port.Burns.Contains(_item):
                    NoOneRefuels.Add((id, CauseOf(nobody)));
                    return true;
                case Machine { Consumes.Count: 0 }:
                    Consumers.Add(id);
                    return true;
                case Consumer { BurnsKnownFuel: false, Inventory: { } inventory }:
                    return Store(inventory);
                case (Machine or Consumer) and { } receiver when receiver.Accepts(_item):
                    Consumers.Add(id);
                    return true;
                default:
                    Nowhere.Add(id);
                    return true;
            }

            bool Store(Inventory? inventory)
            {
                if (inventory?.Takes(_item) == false)
                {
                    FullStores.Add(id);
                    return true;
                }

                return false;
            }
        }
    }
}
