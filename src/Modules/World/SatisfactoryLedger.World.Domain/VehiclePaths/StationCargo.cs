namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed class StationCargo
{
    private readonly VehiclePathLayout _layout;
    private readonly WorldGraph _world;
    private readonly Dictionary<BuildableId, HashSet<ItemId>> _loadedAt;

    public StationCargo(VehiclePathLayout layout, WorldGraph world)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(world);
        _layout = layout;
        _world = world;
        _loadedAt = layout.Stations.Where(station => !station.Unloads).ToDictionary(station => station.Id, LoadedAt);
    }

    public IReadOnlySet<ItemId> Of(TruckStation station)
    {
        ArgumentNullException.ThrowIfNull(station);
        return station.Unloads ? UnloadedAt(station) : _loadedAt[station.Id];
    }

    private HashSet<ItemId> LoadedAt(TruckStation station)
    {
        IReadOnlySet<ItemId> burns = _world.Find(station.Id) switch
        {
            Consumer consumer => consumer.Burns,
            Provider provider => provider.Burns,
            _ => new HashSet<ItemId>(),
        };
        return [.. HeldAt(station), .. OnTheBeltsInto(station.Id).Where(item => !burns.Contains(item))];
    }

    private HashSet<ItemId> UnloadedAt(TruckStation station) =>
        [.. HeldAt(station), .. _layout.Vehicles.SelectMany(vehicle => BroughtBy(vehicle, station))];

    private HashSet<ItemId> HeldAt(TruckStation station)
    {
        IReadOnlyDictionary<ItemId, decimal>? holds = _world.Find(station.Id) switch
        {
            Consumer consumer => consumer.Inventory?.Holds,
            Provider provider => provider.Stock,
            _ => null,
        };
        return [.. (holds ?? new Dictionary<ItemId, decimal>()).Where(entry => entry.Value > 0).Select(entry => entry.Key)];
    }

    private HashSet<ItemId> BroughtBy(Vehicle vehicle, TruckStation station)
    {
        HashSet<ItemId> brought = [];
        List<TruckStation?> stops = [.. vehicle.Stops.Select(_layout.StationAt)];
        for (int at = 0; at < stops.Count; at++)
        {
            if (stops[at]?.Id != station.Id)
            {
                continue;
            }

            brought.UnionWith(Enumerable.Range(1, stops.Count - 1)
                .Select(back => stops[(at - back + stops.Count) % stops.Count])
                .OfType<TruckStation>()
                .TakeWhile(stop => !stop.Unloads)
                .Where(stop => stop.Fluid == station.Fluid)
                .SelectMany(stop => _loadedAt[stop.Id]));
        }

        return brought;
    }

    private HashSet<ItemId> OnTheBeltsInto(BuildableId id)
    {
        HashSet<ItemId> items = [];
        HashSet<BuildableId> visited = [id];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (Logistics logistics in _world.Upstream(current).OfType<Logistics>()
                         .Where(logistics => logistics.SortRules.Count == 0 && visited.Add(logistics.Id)))
            {
                items.UnionWith(logistics.Carrying.Where(entry => entry.Value > 0).Select(entry => entry.Key));
                queue.Enqueue(logistics.Id);
            }
        }

        return items;
    }
}
