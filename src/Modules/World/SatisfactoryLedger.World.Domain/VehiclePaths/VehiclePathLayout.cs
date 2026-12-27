using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed class VehiclePathLayout
{
    private static readonly IComparer<PathBlock> BlockOrder = Comparer<PathBlock>.Create((a, b) =>
        string.CompareOrdinal(a.Path.Id, b.Path.Id) is var byPath and not 0 ? byPath : a.Index.CompareTo(b.Index));

    private readonly Dictionary<Vehicle, VehicleRoute> routes = new(ReferenceEqualityComparer.Instance);

    private readonly Dictionary<VehicleType, ShortestWay> ways = [];

    private readonly Dictionary<BuildableId, TruckStation> stationAt;

    private readonly Dictionary<BuildableId, VehiclePathNetwork> networkOf;

    private readonly Dictionary<BuildableId, int> pathEndsAt;

    private readonly HashSet<BuildableId> inIntersections;

    private readonly Dictionary<PathBlock, HashSet<PathBlock>> overlaps;

    public VehiclePathLayout(IReadOnlyCollection<VehiclePath> paths, IReadOnlyCollection<TruckStation> stations, IReadOnlyCollection<Vehicle> vehicles)
    {
        Paths = paths;
        Stations = stations;
        Vehicles = vehicles;
        stationAt = stations.GroupBy(station => station.DockingNode).ToDictionary(group => group.Key, group => group.First());
        Networks = NetworksOf(paths, stations);
        networkOf = Networks
            .SelectMany(network => network.Nodes.Concat(network.Stations.Select(station => station.Id)).Select(id => (Id: id, Network: network)))
            .DistinctBy(entry => entry.Id)
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        overlaps = OverlapsBetween(paths);
        IntersectionGroups = IntersectionGroupsOf(overlaps);
        pathEndsAt = paths.SelectMany(path => new[] { path.Start, path.End }).CountBy(node => node).ToDictionary();
        inIntersections = [.. IntersectionGroups.SelectMany(group => group.Paths)];
        NodePlaces = paths
            .Where(path => path.Curve.Count > 0)
            .SelectMany(path => new[] { (Node: path.Start, path.Curve[0].Location), (Node: path.End, path.Curve[^1].Location) })
            .DistinctBy(end => end.Node)
            .ToDictionary(end => end.Node, end => end.Location);
    }

    public IReadOnlyCollection<VehiclePath> Paths { get; }

    public IReadOnlyCollection<TruckStation> Stations { get; }

    public IReadOnlyCollection<Vehicle> Vehicles { get; }

    public IReadOnlyDictionary<ItemId, decimal> FuelMegajoules { get; init; } = new Dictionary<ItemId, decimal>();

    public IReadOnlyList<VehiclePathNetwork> Networks { get; }

    public IReadOnlyList<IntersectionGroup> IntersectionGroups { get; }

    public IReadOnlyDictionary<BuildableId, PointInMetres> NodePlaces { get; }

    public VehiclePathNetwork? NetworkOf(BuildableId nodeOrStation) => networkOf.GetValueOrDefault(nodeOrStation);

    public bool IsUnused(VehiclePathNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        return !Vehicles.Any(vehicle => vehicle.Stops.Any(network.Nodes.Contains));
    }

    public VehiclePathCondition ConditionOf(VehiclePath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path switch
        {
            _ when path.Verdicts.Any(verdict => !verdict.IsValid) => VehiclePathCondition.Invalid,
            _ when IsLoose(path.Start) || IsLoose(path.End) => VehiclePathCondition.LooseEnd,
            _ when inIntersections.Contains(path.Id) => VehiclePathCondition.Intersecting,
            _ => VehiclePathCondition.Connected,
        };
    }

    public IReadOnlySet<PathBlock> OverlapsOf(PathBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        return overlaps.GetValueOrDefault(block, []);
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

    private bool IsLoose(BuildableId pathEnd) => pathEndsAt[pathEnd] == 1 && StationAt(pathEnd) is null;

    private static List<VehiclePathNetwork> NetworksOf(IReadOnlyCollection<VehiclePath> paths, IReadOnlyCollection<TruckStation> stations)
    {
        Joined<BuildableId> nodes = new();
        foreach (VehiclePath path in paths)
        {
            nodes.Join(path.Start, path.End);
        }

        foreach (TruckStation station in stations)
        {
            nodes.Add(station.DockingNode);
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

    private static Dictionary<PathBlock, HashSet<PathBlock>> OverlapsBetween(IReadOnlyCollection<VehiclePath> paths)
    {
        HashSet<BuildableId> legacy = [.. paths.Where(path => path.Legacy).Select(path => path.Id)];
        return paths
            .Where(path => !path.Legacy)
            .SelectMany(path => path.Overlaps.Select(overlap => (Block: new PathBlock(path.Id, overlap.Block), overlap.With)))
            .Where(overlap => !legacy.Contains(overlap.With.Path))
            .SelectMany(overlap => new[] { overlap, (Block: overlap.With, With: overlap.Block) })
            .GroupBy(overlap => overlap.Block, overlap => overlap.With)
            .ToDictionary(group => group.Key, group => group.ToHashSet());
    }

    private static List<IntersectionGroup> IntersectionGroupsOf(Dictionary<PathBlock, HashSet<PathBlock>> overlaps)
    {
        Joined<PathBlock> blocks = new();
        foreach ((PathBlock block, HashSet<PathBlock> overlapping) in overlaps)
        {
            foreach (PathBlock other in overlapping)
            {
                blocks.Join(block, other);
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
