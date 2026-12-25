namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed class StationCargo
{
    private readonly VehiclePathLayout _layout;
    private readonly IReadOnlyDictionary<BuildableId, StationInTheFlow> _inTheFlow;
    private readonly Dictionary<BuildableId, HashSet<ItemId>> _loadedAt;

    public StationCargo(VehiclePathLayout layout, IReadOnlyDictionary<BuildableId, StationInTheFlow> inTheFlow)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(inTheFlow);
        _layout = layout;
        _inTheFlow = inTheFlow;
        _loadedAt = layout.Stations.Where(station => !station.Unloads).ToDictionary(station => station.Id, LoadedAt);
    }

    public IReadOnlySet<ItemId> Of(TruckStation station)
    {
        ArgumentNullException.ThrowIfNull(station);
        return station.Unloads ? UnloadedAt(station) : _loadedAt[station.Id];
    }

    private HashSet<ItemId> LoadedAt(TruckStation station) =>
        _inTheFlow.GetValueOrDefault(station.Id) is { } inTheFlow ? [.. HeldAt(station), .. inTheFlow.BeltsBring] : [];

    private HashSet<ItemId> UnloadedAt(TruckStation station) =>
        [.. HeldAt(station), .. _layout.Vehicles.SelectMany(vehicle => BroughtBy(vehicle, station))];

    private HashSet<ItemId> HeldAt(TruckStation station) => Holding.Of(_inTheFlow.GetValueOrDefault(station.Id)?.Stock);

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
}
