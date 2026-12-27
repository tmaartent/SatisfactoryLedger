using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Domain.Rails.PointInMetres;

namespace SatisfactoryLedger.World.Pipes;

internal static class SnapshotPipeLayout
{
    private const int SecondsPerMinute = 60;

    private const double BufferMetres = 8;

    private const double IndustrialBufferMetres = 12;

    private const string IndustrialBuffer = "Build_IndustrialTank_C";

    private const string Mk2Pipe = "Build_PipelineMK2";

    extension(PipeLayoutDocument)
    {
        public static PipeLayoutDocument From(SnapshotDocument snapshot)
        {
            Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
            WorldGraph graph = snapshot.ToWorldGraph();
            List<ItemId> fluids = [.. snapshot.Fluids.Select(ItemId.Of)];
            Dictionary<string, RecipeDocument> recipes = snapshot.Recipes.ToDictionary(recipe => recipe.Id, StringComparer.Ordinal);

            Dictionary<string, HashSet<ItemId>> carried = NetworkFluids(snapshot, byId, graph, fluids);
            ItemId? Pick(IEnumerable<ItemId> candidates, string pipe)
            {
                List<ItemId> all = [.. candidates];
                return all.FirstOrDefault(carried.GetValueOrDefault(pipe, []).Contains) ?? all.FirstOrDefault();
            }

            (ItemId? Fluid, Rate Rate) PutsIn(string building, string pipe) => graph.Find(BuildableId.Of(building)) switch
            {
                Provider { Offer: { } offer } when fluids.Contains(offer.Item) => (offer.Item, offer.PerMinute),
                { } found when Pick(fluids.Where(fluid => found.ProductionOf(fluid) > Rate.Zero), pipe) is { } fluid => (fluid, found.ProductionOf(fluid)),
                _ => (null, Rate.Zero),
            };
            (ItemId? Fluid, Rate Rate) Takes(string building, string pipe) => graph.Find(BuildableId.Of(building)) is { } found
                && Pick(fluids.Where(fluid => found.DemandOf(fluid) > Rate.Zero), pipe) is { } fluid
                    ? (fluid, found.DemandOf(fluid))
                    : (null, Rate.Zero);

            bool IsSecondary(string building, ItemId? fluid) => fluid is not null
                && byId[building].Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made) && made.Outputs[0].Item != fluid.Id;
            HashSet<string> carryingGas = CarryingGas(snapshot, byId, graph);
            (List<PipePieceDocument> heights, List<FluidOutputDocument> outputs) = snapshot.Pumps is null ? ([], []) : Inputs(snapshot, byId, carryingGas);

            List<PipeEndDocument> ends =
            [
                .. snapshot.Connections
                    .SelectMany(connection => new[]
                    {
                        (Pipe: connection.From, Building: connection.To, PutsIn: false),
                        (Pipe: connection.To, Building: connection.From, PutsIn: true),
                    })
                    .Where(end => byId.TryGetValue(end.Pipe, out BuildableDocument? pipe) && pipe.IsPipePiece
                        && byId.TryGetValue(end.Building, out BuildableDocument? building) && !building.IsPipePiece
                        && building.Kind != LogisticsKind.PipeNetwork)
                    .Distinct()
                    .Select(end =>
                    {
                        (ItemId? fluid, Rate rate) = end.PutsIn ? PutsIn(end.Building, end.Pipe) : Takes(end.Building, end.Pipe);
                        return new PipeEndDocument(
                            end.Building,
                            end.Pipe,
                            byId[end.Building].BuildableKind == BuildableKind.Station,
                            end.PutsIn,
                            rate.ToExactString(),
                            end.PutsIn ? null : EndBeside(byId[end.Pipe], byId[end.Building].Position),
                            fluid?.Id,
                            end.PutsIn && IsSecondary(end.Building, fluid));
                    }),
            ];

            List<PipeEndHeightDocument> endHeights = [];
            foreach (Snapshots.PipeLinkDocument link in snapshot.PipeLinks ?? [])
            {
                foreach ((string pipe, string next) in new[] { (link.A, link.B), (link.B, link.A) })
                {
                    if (byId[pipe].Curve is { Count: > 0 })
                    {
                        endHeights.Add(new PipeEndHeightDocument(pipe, next, EndBeside(byId[pipe], byId[next].Position)));
                    }
                }
            }

            return new PipeLayoutDocument(
                PipeLayoutDocument.CurrentVersion,
                [.. snapshot.Buildables.Where(buildable => buildable.IsPipePiece).Select(PartOf)],
                [.. (snapshot.PipeLinks ?? []).Select(link => new Contracts.Pipes.PipeLinkDocument(link.A, link.B))],
                [.. snapshot.PipeNetworks().Select(network => new PipeNetworkDocument([.. network], network.Overlaps(carryingGas)))],
                ends,
                [.. ends.Select(end => end.Building).Distinct(StringComparer.Ordinal).Select(id => byId[id])
                    .Select(building => new PipeBuildingDocument(building.Id, building.ClassName, building.Recipe))],
                KnownFacts(snapshot),
                heights,
                outputs,
                endHeights);
        }
    }

    private static Dictionary<string, HashSet<ItemId>> NetworkFluids(
        SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId, WorldGraph graph, List<ItemId> fluids)
    {
        ILookup<string, string> putInBy = PutInBy(snapshot, byId);
        Dictionary<string, HashSet<ItemId>> carried = new(StringComparer.Ordinal);
        foreach (IReadOnlySet<string> network in snapshot.PipeNetworks())
        {
            HashSet<ItemId> held =
            [
                .. network.SelectMany(id => byId[id].Contents?.Keys ?? Enumerable.Empty<string>()).Select(ItemId.Of).Where(fluids.Contains),
                .. network.SelectMany(id => putInBy[id]).Select(building => graph.Find(BuildableId.Of(building)))
                    .Select(found => found is null ? [] : fluids.Where(fluid => found.ProductionOf(fluid) > Rate.Zero).ToList())
                    .Where(made => made.Count == 1).Select(made => made[0]),
            ];
            foreach (string id in network)
            {
                carried[id] = held;
            }
        }

        return carried;
    }

    private static ILookup<string, string> PutInBy(SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId) =>
        snapshot.Connections.Where(connection => byId.TryGetValue(connection.To, out BuildableDocument? pipe) && pipe.IsPipePiece)
            .ToLookup(connection => connection.To, connection => connection.From, StringComparer.Ordinal);

    private static HashSet<string> CarryingGas(SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId, WorldGraph graph)
    {
        HashSet<string> gases = [.. snapshot.Gases ?? []];
        if (gases.Count == 0)
        {
            return [];
        }

        ILookup<string, string> putInBy = PutInBy(snapshot, byId);
        List<ItemId> fluids = [.. snapshot.Fluids.Select(ItemId.Of)];

        bool IsGasLine(IReadOnlySet<string> network)
        {
            List<string> held = [.. network.SelectMany(id => byId[id].Contents?.Keys ?? Enumerable.Empty<string>())];
            return held.Count > 0
                ? held.Any(gases.Contains)
                : network.SelectMany(id => putInBy[id])
                    .Select(building => OneFluidPutOutBy(graph.Find(BuildableId.Of(building)), fluids))
                    .Any(fluid => fluid is not null && gases.Contains(fluid.Id));
        }

        return [.. snapshot.PipeNetworks().Where(IsGasLine).SelectMany(network => network)];
    }

    private static ItemId? OneFluidPutOutBy(Buildable? building, IReadOnlyCollection<ItemId> fluids)
    {
        List<ItemId> made = building switch
        {
            Provider { Offer: { } offer } when fluids.Contains(offer.Item) => [offer.Item],
            { } found => [.. fluids.Where(fluid => found.ProductionOf(fluid) > Rate.Zero)],
            null => [],
        };
        return made.Count == 1 ? made[0] : null;
    }

    private static (List<PipePieceDocument> Pieces, List<FluidOutputDocument> Outputs) Inputs(
        SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId, HashSet<string> carryingGas)
    {
        Dictionary<string, decimal> lifts = (snapshot.Pumps ?? []).ToDictionary(pump => pump.Id, pump => pump.HeadLiftMetres, StringComparer.Ordinal);
        List<PipePieceDocument> pieces =
        [
            .. snapshot.Buildables.Where(buildable => buildable.IsPipePiece).Where(buildable => buildable.Curve is { Count: > 0 } || buildable.Position is not null)
                .Select(buildable => new PipePieceDocument(
                    buildable.Id,
                    TopOf(buildable),
                    buildable.PumpsInto is { } outlet && lifts.TryGetValue(buildable.ClassName, out decimal lift)
                        ? new PumpLiftDocument((double)lift, outlet)
                        : null,
                    carryingGas.Contains(buildable.Id)))
        ];
        HashSet<string> pieceIds = [.. pieces.Select(piece => piece.Id)];

        Func<BuildableDocument, bool> putsOutFluid = PutsOutFluid(snapshot);
        List<FluidOutputDocument> outputs =
        [
            .. snapshot.Connections
                .Where(connection => pieceIds.Contains(connection.To)
                    && byId.TryGetValue(connection.From, out BuildableDocument? from) && putsOutFluid(from))
                .Select(connection => new FluidOutputDocument(connection.To, EndBeside(byId[connection.To], byId[connection.From].Position)))
        ];
        return (pieces, outputs);
    }

    private static Func<BuildableDocument, bool> PutsOutFluid(SnapshotDocument snapshot)
    {
        HashSet<string> fluids = [.. snapshot.Fluids];
        Dictionary<string, RecipeDocument> recipes = snapshot.Recipes.ToDictionary(recipe => recipe.Id, StringComparer.Ordinal);
        Dictionary<string, string> nodes = snapshot.ResourceNodes.ToDictionary(node => node.Name, node => node.Resource, StringComparer.Ordinal);
        return building => building.Role switch
        {
            BuildableDocumentRole.Machine => building.Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made)
                && made.Outputs.Any(output => fluids.Contains(output.Item)),
            BuildableDocumentRole.Provider when (building.Resource ?? (building.Node is { } node ? nodes.GetValueOrDefault(node) : null)) is { } resource =>
                fluids.Contains(resource),
            BuildableDocumentRole.Provider => true,
            _ => false,
        };
    }

    private static KnownPipeFacts KnownFacts(SnapshotDocument snapshot) =>
        (snapshot.Pumps is not null ? KnownPipeFacts.PumpDirection : KnownPipeFacts.None)
        | (KnowsPumpPowerAndValves(snapshot) ? KnownPipeFacts.PumpPowerAndValveDirection : KnownPipeFacts.None)
        | (snapshot.Gases is not null ? KnownPipeFacts.Gases : KnownPipeFacts.None);

    private static bool KnowsPumpPowerAndValves(SnapshotDocument snapshot)
    {
        List<BuildableDocument> pumps = [.. snapshot.Buildables.Where(buildable => GameClasses.IsPump(buildable.ClassName))];
        return pumps.Count > 0
            ? pumps.All(pump => pump.HasPowerConnection is not null)
            : snapshot.Buildables.Where(buildable => GameClasses.IsValve(buildable.ClassName)).All(valve => valve.PumpsInto is not null);
    }

    private static PipePartDocument PartOf(BuildableDocument piece) => new(
        piece.Id,
        piece.ClassName,
        piece.Kind switch
        {
            LogisticsKind.PipeJunction => PipePartKind.Junction,
            LogisticsKind.FluidBuffer => PipePartKind.Buffer,
            _ when GameClasses.IsPump(piece.ClassName) => PipePartKind.Pump,
            _ when GameClasses.IsValve(piece.ClassName) => PipePartKind.Valve,
            _ => PipePartKind.Pipe,
        },
        PositionOf(piece),
        piece.HasPowerConnection,
        piece.PumpsInto,
        piece.FlowLimit is { } perSecond ? Rate.PerMinute(perSecond * SecondsPerMinute).ToExactString() : null,
        piece.Curve is { Count: > 0 },
        piece.Kind == LogisticsKind.FluidBuffer && piece.Position is { } at
            ? (at.Z / CentimetresPerMetre) + (piece.ClassName == IndustrialBuffer ? IndustrialBufferMetres : BufferMetres)
            : null,
        piece.ClassName.StartsWith(Mk2Pipe, StringComparison.Ordinal),
        piece.Curve is { Count: > 0 } curve ? curve.Min(point => point.Location.Z) / CentimetresPerMetre : null,
        piece.Curve is { Count: > 0 } arc ? arc.Max(point => point.Location.Z) / CentimetresPerMetre : piece.Position?.Z / CentimetresPerMetre);

    private static PipePositionDocument? PositionOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : piece.Position) is { } at
            ? new PipePositionDocument(at.X / CentimetresPerMetre, at.Y / CentimetresPerMetre, at.Z / CentimetresPerMetre)
            : null;

    private static double TopOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve.Max(point => point.Location.Z) : piece.Position!.Z) / CentimetresPerMetre;

    private static double EndBeside(BuildableDocument pipe, PositionDocument? building)
    {
        if (pipe.Curve is not { Count: > 0 } curve)
        {
            return pipe.Position!.Z / CentimetresPerMetre;
        }

        PositionDocument first = curve[0].Location;
        PositionDocument last = curve[^1].Location;
        return (building is null || Distance(first, building) <= Distance(last, building) ? first.Z : last.Z) / CentimetresPerMetre;
    }

    private static double Distance(PositionDocument a, PositionDocument b) =>
        Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2) + Math.Pow(a.Z - b.Z, 2));
}
