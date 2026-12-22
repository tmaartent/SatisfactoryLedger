namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed class VehiclePathLayout
{
    private static readonly IComparer<PathBlock> BlockOrder = Comparer<PathBlock>.Create((a, b) =>
        string.CompareOrdinal(a.Path.Id, b.Path.Id) is var byPath and not 0 ? byPath : a.Index.CompareTo(b.Index));

    public VehiclePathLayout(IReadOnlyCollection<VehiclePath> paths, IReadOnlyCollection<TruckStation> stations, IReadOnlyCollection<Vehicle> vehicles)
    {
        Paths = paths;
        Stations = stations;
        Vehicles = vehicles;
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
