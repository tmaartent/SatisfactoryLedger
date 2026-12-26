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
        Dictionary<BuildableId, VehiclePathNetwork> networkOf = layout.Networks
            .SelectMany(network => network.Nodes.Concat(network.Stations.Select(station => station.Id)).Select(sitsAt => (SitsAt: sitsAt, Network: network)))
            .DistinctBy(entry => entry.SitsAt)
            .ToDictionary(entry => entry.SitsAt, entry => entry.Network);
        return VehiclePathDesignRiskKinds.Ranking.Checked(
            [.. StationsOffThePaths(layout).Concat(DeadEnds(layout)).Select(risk => risk with { NearestStation = NearestStation.To(risk.Place, StationsBeside(risk, networkOf)) })],
            ByWhatItSitsAt);
    }

    private static IEnumerable<(string Name, PointInMetres At)> StationsBeside(VehiclePathDesignRisk risk, Dictionary<BuildableId, VehiclePathNetwork> networkOf) =>
        networkOf.TryGetValue(risk.SitsAt, out VehiclePathNetwork? network)
            ? network.Stations.Where(station => station.Id != risk.SitsAt).Select(station => (station.Name, station.Place))
            : [];

    private static IEnumerable<VehiclePathDesignRisk> StationsOffThePaths(VehiclePathLayout layout) =>
        layout.Networks
            .Where(network => network.Paths.Count == 0)
            .SelectMany(network => network.Stations)
            .Select(station => new VehiclePathDesignRisk(
                VehiclePathDesignRiskKind.StationOffThePaths,
                station.Id,
                [],
                station.Place,
                layout.NodePlaces.Count == 0 ? [] : [new DesignRiskNumber("nearest path node", Metres: layout.NodePlaces.Values.Min(node => node.DistanceTo(station.Place)))],
                Unused: false)
            {
                Station = station.Name,
            });

    private static IEnumerable<VehiclePathDesignRisk> DeadEnds(VehiclePathLayout layout)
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
                layout.NodePlaces.GetValueOrDefault(end.Node),
                [],
                end.Unused)
            {
                Way = arriving.Contains(end.Node) ? DeadEndWay.OnlyArrive : DeadEndWay.OnlyLeave,
            });
    }
}
