using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.Domain.Tracing;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal static class FactoryTraces
{
    public static IReadOnlyList<FactoryTrace> TraceAll(SnapshotDocument snapshot, FoundationsDocument? foundations, IEnumerable<StoredFactory> factories)
    {
        Dictionary<string, BuildableDocument> buildables = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);

        ILookup<string, string> piecesOfHub = PiecesOfEachHub(snapshot);

        SnapshotFactories inSnapshot = SnapshotFactories.Of(snapshot, factories);

        var onSlabs = new FactoriesOnSlabs(snapshot, buildables, foundations, inSnapshot.Owners);

        return
        [
            .. inSnapshot.Factories.Select(traced =>
            {
                StoredFactory factory = traced.Factory;
                List<BuildableReference> missing = [.. traced.Missing.Select(machine => new BuildableReference(machine.Id, machine.ClassName))];
                if (!traced.IsTraceable)
                {
                    return new FactoryTrace(factory.Id, factory.Name, false, [], 0, [], [], [], Roof: null, [], [], missing);
                }

                FactoryMembers members = traced.Members;
                List<string> ownLogistics = WithEachHubOpenedIntoItsPieces(members.Logistics, buildables, piecesOfHub);
                FloorsOfAFactory floors = onSlabs.FloorsOf(members.Machines, ownLogistics);
                return new FactoryTrace(
                    factory.Id,
                    factory.Name,
                    true,
                    [
                        .. members.Machines
                            .Select(id => (Machine: buildables[id.Id], Owner: inSnapshot.Owners[id]))
                            .Select(found => new MachineSummary(found.Machine.Id, found.Machine.ClassName, found.Machine.Recipe, found.Owner))
                            .OrderBy(machine => machine.Id, StringComparer.Ordinal)
                    ],
                    members.Logistics.Count,
                    ownLogistics,
                    onSlabs.SlabsOf(factory.Id),
                    FloorSummary.AllOf(floors),
                    RoofSummary.Of(floors.Roof),
                    Summaries(members.Outputs, buildables),
                    Summaries(members.Inputs, buildables),
                    missing);
            })
        ];
    }

    public static FactoryPreview Preview(SnapshotDocument snapshot, IEnumerable<string> machines, AnalysisDocument? analysis)
    {
        Dictionary<string, BuildableDocument> buildables = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        List<BuildableId> chosen = [.. machines
            .Distinct(StringComparer.Ordinal)
            .Where(id => buildables.TryGetValue(id, out BuildableDocument? buildable) && buildable.IsMachineOrGenerator)
            .Select(BuildableId.Of)];
        if (chosen.Count == 0)
        {
            return new FactoryPreview([], [], [], [], [], [], []);
        }

        WorldGraph world = snapshot.ToWorldGraph();
        var definition = new FactoryDefinition(chosen);
        FactoryMembers members = definition.TraceMembers(world, snapshot.Fluids.Select(ItemId.Of).ToHashSet());
        FlowReadings? readings = analysis is null ? null : AnalysisReadings.Of(world, analysis);
        return new FactoryPreview(
            WithEachHubOpenedIntoItsPieces(members.Logistics, buildables, PiecesOfEachHub(snapshot)),
            Summaries(members.Outputs, buildables),
            Summaries(members.Inputs, buildables),
            PerItem(members.Outputs, (output, item) => FactoryHandovers.Leaving(world, readings!, output, item), readings is not null),
            PerItem(members.Inputs, (input, item) => FactoryHandovers.Arriving(world, readings!, members, input, item), readings is not null),
            [.. definition.ConnectedIn(world).Select(id => id.Id).Order(StringComparer.Ordinal)],
            [.. definition.SuppliesIn(world).Select(id => id.Id).Order(StringComparer.Ordinal)],
            readings is null ? null : SnapshotAnalysis.PowerOf(snapshot, members, readings));
    }

    private static ILookup<string, string> PiecesOfEachHub(SnapshotDocument snapshot) =>
        snapshot.HubOfPipePieces().ToLookup(entry => entry.Value, entry => entry.Key, StringComparer.Ordinal);

    private static List<string> WithEachHubOpenedIntoItsPieces(
        IReadOnlySet<BuildableId> logistics, Dictionary<string, BuildableDocument> buildables, ILookup<string, string> piecesOfHub) =>
    [
        .. logistics
            .SelectMany(piece => buildables[piece.Id].Kind == LogisticsKind.PipeNetwork ? piecesOfHub[piece.Id] : [piece.Id])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal),
    ];

    private static List<PreviewItem> PerItem(IEnumerable<FactoryConnection> connections, Func<FactoryConnection, ItemId, double> crossing, bool known)
    {
        Dictionary<string, double> perItem = new(StringComparer.Ordinal);
        foreach (FactoryConnection connection in connections)
        {
            foreach (ItemId item in connection.Items)
            {
                perItem[item.Id] = perItem.GetValueOrDefault(item.Id) + (known ? crossing(connection, item) : 0);
            }
        }

        return
        [
            .. perItem.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new PreviewItem(entry.Key, known ? SnapshotAnalysis.Round(entry.Value) : null)),
        ];
    }

    private static List<ConnectionSummary> Summaries(IEnumerable<FactoryConnection> connections, Dictionary<string, BuildableDocument> buildables)
    {
        BuildableReference Reference(BuildableId id) => new(id.Id, buildables[id.Id].ClassName);
        return
        [
            .. connections
                .Select(connection => new ConnectionSummary(
                    Reference(connection.Inside),
                    connection.Outside is { } outside ? Reference(outside) : null,
                    [.. connection.Items.Select(item => item.Id)]))
                .OrderBy(connection => connection.Inside.Id, StringComparer.Ordinal),
        ];
    }
}
