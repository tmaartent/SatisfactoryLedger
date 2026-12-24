namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed class StationCargo
{
    private readonly VehiclePathLayout _layout;
    private readonly IReadOnlyDictionary<BuildableId, StationInTheFlow> _inTheFlow;
    private readonly IReadOnlyDictionary<BuildableId, TruckStationRefuelling> _refuelling;
    private readonly Dictionary<BuildableId, HashSet<ItemId>> _loadedAt;

    public StationCargo(
        VehiclePathLayout layout,
        IReadOnlyDictionary<BuildableId, StationInTheFlow> inTheFlow,
        IReadOnlyDictionary<BuildableId, TruckStationRefuelling> refuelling)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(inTheFlow);
        ArgumentNullException.ThrowIfNull(refuelling);
        _layout = layout;
        _inTheFlow = inTheFlow;
        _refuelling = refuelling;
        _loadedAt = layout.Stations.Where(station => !station.Unloads).ToDictionary(station => station.Id, LoadedAt);
    }

    public IReadOnlySet<ItemId> Of(TruckStation station)
    {
        ArgumentNullException.ThrowIfNull(station);
        return station.Unloads ? UnloadedAt(station) : _loadedAt[station.Id];
    }

    private HashSet<ItemId> LoadedAt(TruckStation station)
    {
        if (_inTheFlow.GetValueOrDefault(station.Id) is not { } inTheFlow)
        {
            return [];
        }

        HashSet<ItemId> fuel = inTheFlow.InSlot is { Count: > 0 } inSlot ? [.. inSlot]
            : _refuelling.GetValueOrDefault(station.Id)?.FuelWithAnEmptySlot is { } only ? [only]
            : [];
        return [.. HeldAt(station), .. inTheFlow.BeltsBring.Where(item => !fuel.Contains(item))];
    }

    private HashSet<ItemId> UnloadedAt(TruckStation station) =>
        [.. HeldAt(station), .. _layout.Vehicles.SelectMany(vehicle => BroughtBy(vehicle, station))];

    private HashSet<ItemId> HeldAt(TruckStation station) =>
        [.. (_inTheFlow.GetValueOrDefault(station.Id)?.Stock ?? new Dictionary<ItemId, decimal>()).Where(entry => entry.Value > 0).Select(entry => entry.Key)];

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
