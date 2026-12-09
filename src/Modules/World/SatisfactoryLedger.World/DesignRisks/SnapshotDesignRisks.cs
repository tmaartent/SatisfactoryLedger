using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using FoundKind = SatisfactoryLedger.World.Domain.Pipes.DesignRiskKind;
using PipeDesignRisks = SatisfactoryLedger.World.Domain.Pipes.DesignRisks;

namespace SatisfactoryLedger.World.DesignRisks;

internal static class SnapshotDesignRisks
{
    private const double CentimetresPerMetre = 100;

    private const int SecondsPerMinute = 60;

    private const double BufferMetres = 8;

    private const double IndustrialBufferMetres = 12;

    private const string IndustrialBuffer = "Build_IndustrialTank_C";

    private const string Mk2Pipe = "Build_PipelineMK2";


    public static DesignRisksResponse For(SnapshotDocument snapshot)
    {
        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        DesignRiskReport report = PipeDesignRisks.Find(LayoutOf(snapshot, byId));
        List<(DesignRiskKind Kind, DesignRisk Risk)> risks = HalfOf<DesignRiskKind>(report.Risks);
        List<(NeedlessPartKind Kind, DesignRisk Risk)> needless = HalfOf<NeedlessPartKind>(report.Risks);
        return new DesignRisksResponse(
            [
                .. risks.Select(found => new DesignRiskResponse(
                    found.Kind,
                    found.Risk.Piece.Id,
                    PositionOf(byId[found.Risk.Piece.Id]),
                    MachinesOf(found.Risk.Machines, byId),
                    found.Risk.Unconnected,
                    [.. found.Risk.Numbers.Select(ToResponse)],
                    found.Risk.Placement)),
            ],
            [
                .. KindsOf(risks, report.Unchecked, (kind, row, count, notCheckedBecause) =>
                    new DesignRiskKindResponse(kind, row.Title, row.Summary, row.Pages, count, notCheckedBecause is null, notCheckedBecause)),
            ],
            [
                .. needless.Select(found => new NeedlessPartResponse(
                    found.Kind,
                    found.Risk.Piece.Id,
                    PositionOf(byId[found.Risk.Piece.Id]),
                    MachinesOf(found.Risk.Machines, byId),
                    found.Risk.Unconnected,
                    [.. found.Risk.Numbers.Select(ToResponse)])),
            ],
            [
                .. KindsOf(needless, report.Unchecked, (kind, row, count, notCheckedBecause) =>
                    new NeedlessPartKindResponse(kind, row.Title, row.Summary, row.Pages, count, notCheckedBecause is null, notCheckedBecause)),
            ]);
    }

    private static List<(TKind Kind, DesignRisk Risk)> HalfOf<TKind>(IEnumerable<DesignRisk> risks)
        where TKind : struct, Enum =>
        [.. risks.SelectMany(risk => Enum.TryParse(risk.Kind.ToString(), out TKind kind) ? [(kind, risk)] : Array.Empty<(TKind, DesignRisk)>())];

    private static IEnumerable<TResponse> KindsOf<TKind, TResponse>(
        List<(TKind Kind, DesignRisk Risk)> found,
        IReadOnlyDictionary<FoundKind, KnownPipeFacts> notChecked,
        Func<TKind, DesignRiskKindRow, int, string?, TResponse> response)
        where TKind : struct, Enum =>
        Enum.GetValues<TKind>()
            .Select(kind => (Kind: kind, Found: Enum.Parse<FoundKind>(kind.ToString())))
            .Select(kind => response(
                kind.Kind,
                DesignRiskKinds.Of(kind.Found),
                found.Count(risk => risk.Kind.Equals(kind.Kind)),
                notChecked.TryGetValue(kind.Found, out KnownPipeFacts missing) ? DesignRiskKinds.NotCheckedBecause(missing) : null));

    private static List<DesignRiskMachine> MachinesOf(IEnumerable<BuildableId> machines, Dictionary<string, BuildableDocument> byId) =>
        [.. machines.Select(machine => byId[machine.Id]).Select(machine => new DesignRiskMachine(machine.Id, machine.ClassName, machine.Recipe))];

    private static PipeLayout LayoutOf(SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId)
    {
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
        HashSet<string> carryingGas = PipeHeadLifts.CarryingGas(snapshot);
        (List<PipePiece> heights, List<FluidOutput> outputs) = snapshot.Pumps is null ? ([], []) : PipeHeadLifts.Inputs(snapshot, byId);

        List<PipeEnd> ends =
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
                    return new PipeEnd(
                        BuildableId.Of(end.Building),
                        BuildableId.Of(end.Pipe),
                        byId[end.Building].BuildableKind == BuildableKind.Station,
                        end.PutsIn,
                        rate,
                        end.PutsIn ? null : PipeHeadLifts.EndBeside(byId[end.Pipe], byId[end.Building].Position),
                        fluid,
                        end.PutsIn && IsSecondary(end.Building, fluid));
                }),
        ];

        Dictionary<(BuildableId Pipe, BuildableId Next), double> endHeights = [];
        foreach (PipeLinkDocument link in snapshot.PipeLinks ?? [])
        {
            foreach ((string pipe, string next) in new[] { (link.A, link.B), (link.B, link.A) })
            {
                if (byId[pipe].Curve is { Count: > 0 })
                {
                    endHeights[(BuildableId.Of(pipe), BuildableId.Of(next))] = PipeHeadLifts.EndBeside(byId[pipe], byId[next].Position);
                }
            }
        }
        return new PipeLayout(
            [.. snapshot.Buildables.Where(buildable => buildable.IsPipePiece).Select(piece => PartOf(piece, carryingGas.Contains(piece.Id)))],
            [.. (snapshot.PipeLinks ?? []).Select(link => (BuildableId.Of(link.A), BuildableId.Of(link.B)))],
            [.. snapshot.PipeNetworks().Select(network => (IReadOnlySet<BuildableId>)network.Select(BuildableId.Of).ToHashSet())],
            ends,
            KnownFacts(snapshot),
            heights,
            outputs,
            endHeights);
    }

    private static Dictionary<string, HashSet<ItemId>> NetworkFluids(
        SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId, WorldGraph graph, List<ItemId> fluids)
    {
        ILookup<string, string> putInBy = snapshot.Connections.Where(connection => byId.TryGetValue(connection.To, out BuildableDocument? pipe) && pipe.IsPipePiece)
            .ToLookup(connection => connection.To, connection => connection.From, StringComparer.Ordinal);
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

    private static DesignRiskNumber ToResponse(Domain.Pipes.DesignRiskNumber number) => number switch
    {
        { PerMinute: { } rate } => new DesignRiskNumber(number.Name, rate.ToDouble(), "m³/min"),
        { Count: { } count } => new DesignRiskNumber(number.Name, count, count == 1 ? "piece" : "pieces"),
        { Metres: { } metres } => new DesignRiskNumber(number.Name, Math.Round(metres, 1), "m"),
        _ => throw new ArgumentOutOfRangeException(nameof(number), number, "A number with neither a rate nor a count."),
    };

    private static DesignRiskPosition PositionOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : piece.Position) is { } at
            ? new DesignRiskPosition(at.X / CentimetresPerMetre, at.Y / CentimetresPerMetre, at.Z / CentimetresPerMetre)
            : throw new InvalidOperationException($"The pipe piece {piece.Id} has no place in the world.");

    private static PipePart PartOf(BuildableDocument piece, bool carriesGas) => new(
        BuildableId.Of(piece.Id),
        piece.Kind switch
        {
            LogisticsKind.PipeJunction => PipePartKind.Junction,
            LogisticsKind.FluidBuffer => PipePartKind.Buffer,
            _ when GameClasses.IsPump(piece.ClassName) => PipePartKind.Pump,
            _ when GameClasses.IsValve(piece.ClassName) => PipePartKind.Valve,
            _ => PipePartKind.Pipe,
        },
        piece.HasPowerConnection,
        piece.PumpsInto is { } outlet ? BuildableId.Of(outlet) : null,
        piece.FlowLimit is { } perSecond ? Rate.PerMinute(perSecond * SecondsPerMinute) : null,
        carriesGas,
        piece.Curve is { Count: > 0 },
        piece.Kind == LogisticsKind.FluidBuffer && piece.Position is { } at
            ? (at.Z / CentimetresPerMetre) + (piece.ClassName == IndustrialBuffer ? IndustrialBufferMetres : BufferMetres)
            : null,
        piece.ClassName.StartsWith(Mk2Pipe, StringComparison.Ordinal),
        piece.Curve is { Count: > 0 } curve ? curve.Min(point => point.Location.Z) / CentimetresPerMetre : null,
        piece.Curve is { Count: > 0 } arc ? arc.Max(point => point.Location.Z) / CentimetresPerMetre : piece.Position?.Z / CentimetresPerMetre);
}
