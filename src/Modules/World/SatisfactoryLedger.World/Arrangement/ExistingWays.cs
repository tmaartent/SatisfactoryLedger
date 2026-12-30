using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Arrangement;

internal static class ExistingWays
{
    public static ExistingWay? Into(
        WorldGraph world,
        IReadOnlyDictionary<string, BuildableDocument> buildables,
        ILookup<string, string> pipes,
        string building,
        IReadOnlySet<string> machines,
        WorldRectangle area)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(buildables);
        ArgumentNullException.ThrowIfNull(pipes);
        ArgumentNullException.ThrowIfNull(machines);

        IEnumerable<Buildable> Down(BuildableId id) => world.Downstream(id).Concat(Touching(id));
        IEnumerable<Buildable> Up(BuildableId id) => world.Upstream(id).Concat(Touching(id));
        IEnumerable<Buildable> Touching(BuildableId id) => pipes[id.Id].Select(other => world.Find(BuildableId.Of(other))).OfType<Buildable>();
        List<string>? way = Search(buildables, building, machines, Down);
        if (way is null && Search(buildables, building, machines, Up) is { } back)
        {
            way = back;
        }

        return way is null ? null : Entering(PointsOf(way, buildables), area);
    }

    public static ExistingWay? Entering(IReadOnlyList<WorldPoint> way, WorldRectangle area)
    {
        ArgumentNullException.ThrowIfNull(way);
        ArgumentNullException.ThrowIfNull(area);
        if (way.Count == 0 || Inside(way[0], area))
        {
            return null;
        }

        for (int i = 1; i < way.Count; i++)
        {
            if (Inside(way[i], area))
            {
                WorldPoint entry = Crossing(way[i - 1], way[i], area);
                return new ExistingWay(entry, [.. way.Take(i), entry]);
            }
        }

        return null;
    }

    private static List<string>? Search(
        IReadOnlyDictionary<string, BuildableDocument> buildables, string from, IReadOnlySet<string> machines, Func<BuildableId, IEnumerable<Buildable>> next)
    {
        Dictionary<string, string?> before = new(StringComparer.Ordinal) { [from] = null };
        Dictionary<string, double> cost = new(StringComparer.Ordinal) { [from] = 0 };
        PriorityQueue<string, double> open = new([(from, 0.0)]);
        HashSet<string> done = new(StringComparer.Ordinal);
        while (open.TryDequeue(out string? at, out double here))
        {
            if (!done.Add(at))
            {
                continue;
            }

            if (machines.Contains(at))
            {
                List<string> way = [];
                for (string? step = at; step is not null; step = before[step])
                {
                    way.Add(step);
                }

                way.Reverse();
                return way;
            }

            if (at != from && buildables.GetValueOrDefault(at) is { Role: BuildableDocumentRole.Machine })
            {
                continue;
            }

            foreach (Buildable neighbour in next(BuildableId.Of(at)))
            {
                string id = neighbour.Id.Id;
                if (!machines.Contains(id) && neighbour is not Logistics { Kind: not LogisticsKind.PipeNetwork })
                {
                    continue;
                }

                double total = here + Apart(Middle(buildables, at), Middle(buildables, id));
                if (total < cost.GetValueOrDefault(id, double.MaxValue))
                {
                    (cost[id], before[id]) = (total, at);
                    open.Enqueue(id, total);
                }
            }
        }

        return null;
    }

    private static WorldPoint? Middle(IReadOnlyDictionary<string, BuildableDocument> buildables, string id) =>
        buildables.GetValueOrDefault(id) switch
        {
            { Curve: { Count: > 0 } curve } => new WorldPoint(curve[curve.Count / 2].Location.X, curve[curve.Count / 2].Location.Y, curve[curve.Count / 2].Location.Z),
            { Position: { } position } => new WorldPoint(position.X, position.Y, position.Z),
            _ => null,
        };

    private static double Apart(WorldPoint? a, WorldPoint? b) => a is null || b is null ? 0 : Distance(a, b);

    private static List<WorldPoint> PointsOf(List<string> way, IReadOnlyDictionary<string, BuildableDocument> buildables)
    {
        List<BuildableDocument> buildings = [.. way.Select(buildables.GetValueOrDefault).OfType<BuildableDocument>()];
        List<WorldPoint> points = [];
        WorldPoint? before = null;
        foreach ((BuildableDocument building, int index) in buildings.Select((building, index) => (building, index)))
        {
            List<WorldPoint> along = building.Curve is { Count: > 0 } curve
                ? [.. CurvePointDocument.Along(curve).Select(point => new WorldPoint(point.X, point.Y, point.Z))]
                : building.Position is { } position ? [new WorldPoint(position.X, position.Y, position.Z)] : [];
            if ((points.Count > 0 ? points[^1] : before) is { } last && along.Count > 1 && Distance(last, along[^1]) < Distance(last, along[0]))
            {
                along.Reverse();
            }

            if (index == 0 && buildings.Count > 1 && buildings[1].Curve is { Count: > 0 } && along.Count == 1)
            {
                before = along[0];
                continue;
            }

            points.AddRange(along);
        }

        return points;
    }

    private static double Distance(WorldPoint a, WorldPoint b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private static bool Inside(WorldPoint point, WorldRectangle area) =>
        point.X >= area.X0 && point.X <= area.X1 && point.Y >= area.Y0 && point.Y <= area.Y1;

    private static WorldPoint Crossing(WorldPoint outside, WorldPoint inside, WorldRectangle area)
    {
        (double dx, double dy) = (inside.X - outside.X, inside.Y - outside.Y);
        double t = 0;
        foreach ((double delta, double distance) in new[] { (dx, area.X0 - outside.X), (-dx, outside.X - area.X1), (dy, area.Y0 - outside.Y), (-dy, outside.Y - area.Y1) })
        {
            if (delta > 0 && distance > 0)
            {
                t = Math.Max(t, distance / delta);
            }
        }

        double? z = outside.Z is { } from && inside.Z is { } to ? from + (t * (to - from)) : null;
        return new WorldPoint(outside.X + (t * dx), outside.Y + (t * dy), z);
    }
}
