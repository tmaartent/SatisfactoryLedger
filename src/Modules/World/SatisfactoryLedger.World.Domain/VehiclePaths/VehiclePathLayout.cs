namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed class VehiclePathLayout
{
    private static readonly IComparer<PathBlock> BlockOrder = Comparer<PathBlock>.Create((a, b) =>
        string.CompareOrdinal(a.Path.Id, b.Path.Id) is var byPath and not 0 ? byPath : a.Index.CompareTo(b.Index));

    private readonly Dictionary<Vehicle, VehicleRoute> routes = new(ReferenceEqualityComparer.Instance);

    private readonly Dictionary<VehicleType, ShortestWay> ways = [];

    private readonly Dictionary<BuildableId, TruckStation> stationAt;

    public VehiclePathLayout(IReadOnlyCollection<VehiclePath> paths, IReadOnlyCollection<TruckStation> stations, IReadOnlyCollection<Vehicle> vehicles)
    {
        Paths = paths;
        Stations = stations;
        Vehicles = vehicles;
        stationAt = stations.GroupBy(station => station.DockingNode).ToDictionary(group => group.Key, group => group.First());
        Networks = NetworksOf(paths, stations);
        IntersectionGroups = IntersectionGroupsOf(paths);
    }

    public IReadOnlyCollection<VehiclePath> Paths { get; }

    public IReadOnlyCollection<TruckStation> Stations { get; }

    public IReadOnlyCollection<Vehicle> Vehicles { get; }

    public IReadOnlyList<VehiclePathNetwork> Networks { get; }

    public IReadOnlyList<IntersectionGroup> IntersectionGroups { get; }

    public bool IsUnused(VehiclePathNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        return !Vehicles.Any(vehicle => vehicle.Stops.Any(network.Nodes.Contains));
    }

    public TruckStation? StationAt(BuildableId node) => stationAt.GetValueOrDefault(node);

    public decimal? RoundTripSecondsOf(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        return vehicle.Stops
            .GroupBy(stop => stop)
            .OrderBy(visits => visits.Count())
            .Select(visits => StationAt(visits.Key)?.RecordOf(vehicle) is { SecondsBetweenDocks: > 0 } record ? record.SecondsBetweenDocks * visits.Count() : (decimal?)null)
            .FirstOrDefault(seconds => seconds is not null);
    }

    public VehicleRoute RouteOf(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (routes.TryGetValue(vehicle, out VehicleRoute? known))
        {
            return known;
        }

        if (!ways.TryGetValue(vehicle.Type, out ShortestWay? way))
        {
            way = new ShortestWay(Paths, vehicle.Type);
            ways[vehicle.Type] = way;
        }

        VehicleRoute route = new(vehicle.Stops.Count < 2
            ? []
            : [.. vehicle.Stops.Select((stop, index) => way.Between(stop, vehicle.Stops[(index + 1) % vehicle.Stops.Count]))]);
        routes[vehicle] = route;
        return route;
    }

    private static List<VehiclePathNetwork> NetworksOf(IReadOnlyCollection<VehiclePath> paths, IReadOnlyCollection<TruckStation> stations)
    {
        Joined<BuildableId> nodes = new();
        foreach (VehiclePath path in paths)
        {
            nodes.Join(path.Start, path.End);
        }

        foreach (TruckStation station in stations)
        {
            nodes.Join(station.DockingNode, station.DockingNode);
        }

        return
        [
            .. nodes.Groups()
                .Select(group => new VehiclePathNetwork(
                    [.. paths.Where(path => group.Contains(path.Start)).OrderBy(path => path.Id.Id, StringComparer.Ordinal)],
                    group,
                    [.. stations.Where(station => group.Contains(station.DockingNode)).OrderBy(station => station.Id.Id, StringComparer.Ordinal)]))
                .OrderByDescending(network => network.Paths.Count)
                .ThenBy(network => network.Paths.Count > 0 ? network.Paths[0].Id.Id : network.Stations[0].Id.Id, StringComparer.Ordinal),
        ];
    }

    private static List<IntersectionGroup> IntersectionGroupsOf(IReadOnlyCollection<VehiclePath> paths)
    {
        HashSet<BuildableId> legacy = [.. paths.Where(path => path.Legacy).Select(path => path.Id)];
        Joined<PathBlock> blocks = new();
        foreach (VehiclePath path in paths.Where(path => !path.Legacy))
        {
            foreach (BlockOverlap overlap in path.Overlaps.Where(overlap => !legacy.Contains(overlap.With.Path)))
            {
                blocks.Join(new PathBlock(path.Id, overlap.Block), overlap.With);
            }
        }

        return
        [
            .. blocks.Groups()
                .Select(group => new IntersectionGroup([.. group.Order(BlockOrder)]))
                .OrderBy(group => group.Blocks[0], BlockOrder),
        ];
    }
}
