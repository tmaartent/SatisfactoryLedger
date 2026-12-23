using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehiclePathDesignRisks
{
    private static readonly IComparer<VehiclePathDesignRisk> ByWhatItSitsAt =
        Comparer<VehiclePathDesignRisk>.Create((first, second) => StringComparer.Ordinal.Compare(first.SitsAt.Id, second.SitsAt.Id));

    public static RiskReport<VehiclePathDesignRiskKind, VehiclePathDesignRisk> Find(VehiclePathLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        Dictionary<BuildableId, PointInMetres> placeOf = layout.Paths
            .Where(path => path.Curve.Count > 0)
            .SelectMany(path => new[] { (Node: path.Start, path.Curve[0].Location), (Node: path.End, path.Curve[^1].Location) })
            .DistinctBy(end => end.Node)
            .ToDictionary(end => end.Node, end => end.Location);
        return VehiclePathDesignRiskKinds.Ranking.Checked([.. StationsOffThePaths(layout, placeOf), .. DeadEnds(layout, placeOf)], ByWhatItSitsAt);
    }

    private static IEnumerable<VehiclePathDesignRisk> StationsOffThePaths(VehiclePathLayout layout, Dictionary<BuildableId, PointInMetres> placeOf) =>
        layout.Networks
            .Where(network => network.Paths.Count == 0)
            .SelectMany(network => network.Stations)
            .Select(station => new VehiclePathDesignRisk(
                VehiclePathDesignRiskKind.StationOffThePaths,
                station.Id,
                [],
                station.Place,
                placeOf.Count == 0 ? [] : [new DesignRiskNumber("nearest path node", Metres: placeOf.Values.Min(node => node.DistanceTo(station.Place)))],
                Unused: false)
            {
                Station = station.Name,
            });

    private static IEnumerable<VehiclePathDesignRisk> DeadEnds(VehiclePathLayout layout, Dictionary<BuildableId, PointInMetres> placeOf)
    {
        ILookup<BuildableId, BuildableId> arriving = layout.Paths.ToLookup(path => path.End, path => path.Id);
        ILookup<BuildableId, BuildableId> leaving = layout.Paths.ToLookup(path => path.Start, path => path.Id);
        return layout.Networks
            .Select(network => (network.Nodes, Unused: layout.IsUnused(network)))
            .SelectMany(network => network.Nodes.Select(node => (Node: node, network.Unused)))
            .Where(end => arriving.Contains(end.Node) != leaving.Contains(end.Node))
            .Select(end => new VehiclePathDesignRisk(
                VehiclePathDesignRiskKind.DeadEnd,
                end.Node,
                [.. arriving[end.Node].Concat(leaving[end.Node])],
                placeOf.GetValueOrDefault(end.Node),
                [],
                end.Unused)
            {
                Way = arriving.Contains(end.Node) ? DeadEndWay.OnlyArrive : DeadEndWay.OnlyLeave,
            });
    }
}
