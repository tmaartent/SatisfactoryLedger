namespace SatisfactoryLedger.World.Domain.VehiclePaths;

internal sealed class ShortestWay
{
    private const double StepsPerMetre = 100_000;

    private readonly ILookup<BuildableId, (VehiclePath Path, long Steps)> leaving;

    public ShortestWay(IEnumerable<VehiclePath> paths, VehicleType vehicle) =>
        leaving = paths
            .Where(path => Takes(path.Type, vehicle))
            .Select(path => (Path: path, Steps: (long)Math.Round(VirtualLengthOf(path, vehicle) * StepsPerMetre)))
            .ToLookup(edge => edge.Path.Start);

    public VehicleLeg Between(BuildableId from, BuildableId to)
    {
        Dictionary<BuildableId, long> distance = new() { [from] = 0 };
        Dictionary<BuildableId, int> ways = new() { [from] = 1 };
        Dictionary<BuildableId, VehiclePath> arrivedBy = [];
        PriorityQueue<BuildableId, long> next = new();
        next.Enqueue(from, 0);
        while (next.TryDequeue(out BuildableId? node, out long reached))
        {
            if (reached != distance[node] || node == to)
            {
                continue;
            }

            foreach ((VehiclePath path, long steps) in leaving[node])
            {
                long further = reached + steps;
                if (!distance.TryGetValue(path.End, out long known) || further < known)
                {
                    distance[path.End] = further;
                    ways[path.End] = ways[node];
                    arrivedBy[path.End] = path;
                    next.Enqueue(path.End, further);
                }
                else if (further == known)
                {
                    ways[path.End] = Math.Min(2, ways[path.End] + ways[node]);
                }
            }
        }

        if (!distance.TryGetValue(to, out long length))
        {
            return new VehicleLeg(from, to, [], 0, VehicleLegProblem.NoWay);
        }

        if (ways[to] > 1)
        {
            return new VehicleLeg(from, to, [], 0, VehicleLegProblem.Tie);
        }

        List<VehiclePath> way = [];
        for (BuildableId node = to; node != from; node = arrivedBy[node].Start)
        {
            way.Add(arrivedBy[node]);
        }

        way.Reverse();
        return new VehicleLeg(from, to, way, length / StepsPerMetre, null);
    }

    private static bool Takes(VehiclePathType path, VehicleType vehicle) => path switch
    {
        VehiclePathType.Universal => vehicle is not VehicleType.FactoryCart,
        VehiclePathType.Truck => vehicle is VehicleType.Truck or VehicleType.FluidTruck,
        VehiclePathType.Tractor => vehicle is VehicleType.Tractor,
        VehiclePathType.Explorer => vehicle is VehicleType.Explorer,
        VehiclePathType.FactoryCart => vehicle is VehicleType.FactoryCart,
        _ => false,
    };

    private static double VirtualLengthOf(VehiclePath path, VehicleType vehicle)
    {
        VehicleType judged = vehicle is VehicleType.FluidTruck ? VehicleType.Truck : vehicle;
        if ((path.Verdicts.FirstOrDefault(verdict => verdict.For == judged) ?? (path.Verdicts.Count > 0 ? path.Verdicts[0] : null)) is { } verdict)
        {
            return verdict.VirtualLengthMetres;
        }

        return Enumerable.Range(1, Math.Max(0, path.Curve.Count - 1)).Sum(index => path.Curve[index - 1].Location.DistanceTo(path.Curve[index].Location));
    }
}
