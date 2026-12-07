using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

// The domain's class has the name of this namespace.
using PipeDesignRisks = SatisfactoryLedger.World.Domain.Pipes.DesignRisks;

namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>The design risks of a snapshot (#133), from its pipe networks as stored.</summary>
internal static class SnapshotDesignRisks
{
    private const double CentimetresPerMetre = 100;

    private const int SecondsPerMinute = 60;

    /// <summary>How tall a fluid buffer is, and an industrial one (the Pipeline Manual, p. 9).</summary>
    private const double BufferMetres = 8;

    private const double IndustrialBufferMetres = 12;

    private const string IndustrialBuffer = "Build_IndustrialTank_C";

    /// <summary>The start of a Mk.2 pipe's class: with or without its flow indicator.</summary>
    private const string Mk2Pipe = "Build_PipelineMK2";


    public static DesignRisksResponse For(SnapshotDocument snapshot)
    {
        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        DesignRiskReport report = PipeDesignRisks.Find(LayoutOf(snapshot, byId));
        return new DesignRisksResponse(
            [
                .. report.Risks.Select(risk => new DesignRiskResponse(
                    risk.Kind,
                    risk.Piece.Id,
                    PositionOf(byId[risk.Piece.Id]),
                    [.. risk.Machines.Select(machine => byId[machine.Id]).Select(machine => new DesignRiskMachine(machine.Id, machine.ClassName, machine.Recipe))],
                    risk.Unconnected,
                    [.. risk.Numbers.Select(ToResponse)],
                    risk.Placement)),
            ],
            [
                .. Enum.GetValues<DesignRiskKind>().Select(kind =>
                {
                    (string title, string summary, string pages) = DesignRiskTexts.Of(kind);
                    return new DesignRiskKindResponse(kind, title, summary, pages, report.Risks.Count(risk => risk.Kind == kind), !report.Unchecked.Contains(kind));
                }),
            ]);
    }

    private static PipeLayout LayoutOf(SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId)
    {
        // What each fluid output puts in, and each input takes, on paper (ADR-0004): its recipe or extraction rate at its clock.
        WorldGraph graph = snapshot.ToWorldGraph();
        List<ItemId> fluids = [.. snapshot.Fluids.Select(ItemId.Of)];
        Dictionary<string, RecipeDocument> recipes = snapshot.Recipes.ToDictionary(recipe => recipe.Id, StringComparer.Ordinal);

        // Per pipe, the fluids its network holds or is put into: a machine with two fluids has one on each pipe.
        Dictionary<string, HashSet<ItemId>> carried = NetworkFluids(snapshot, byId, graph, fluids);
        ItemId? Pick(IEnumerable<ItemId> candidates, string pipe)
        {
            List<ItemId> all = [.. candidates];
            return all.FirstOrDefault(carried.GetValueOrDefault(pipe, []).Contains) ?? all.FirstOrDefault();
        }

        // An extractor's is its offer (BR-A2); a machine's, its production of the fluid its pipe carries.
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

        // A machine's output that isn't its recipe's main product (the first output, as the Docs file orders them).
        bool IsSecondary(string building, ItemId? fluid) => fluid is not null
            && byId[building].Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made) && made.Outputs[0].Item != fluid.Id;
        HashSet<string> carryingGas = PipeHeadLifts.CarryingGas(snapshot);
        (List<PipePiece> heights, List<FluidOutput> outputs) = snapshot.Pumps is null ? ([], []) : PipeHeadLifts.Inputs(snapshot, byId);

        // A connection between a pipe piece and a building that isn't one: the building at that pipe's end.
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
                    // Each network's hub (ADR-0023) is the model's, not a building.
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
                        // Only an input's end height is read (a feed pipe below the input).
                        end.PutsIn ? null : PipeHeadLifts.EndBeside(byId[end.Pipe], byId[end.Building].Position),
                        fluid,
                        end.PutsIn && IsSecondary(end.Building, fluid));
                }),
        ];

        // Per pipe and a piece it touches, how high the pipe's end beside it is: a junction's arms are compared by it.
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

    /// <summary>
    /// Per pipe, the fluids its network holds in the save or is put into by a building that makes only one: what a
    /// machine with two fluids has on that pipe.
    /// </summary>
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

    /// <summary>
    /// What the snapshot says about its pipe pieces, read from the data itself: a stored snapshot is read back as the
    /// current version whatever version it was imported in (`SnapshotDocument.FromJson`), so its version can't tell.
    /// Which way pumps push came with the list of pumps (version 15); whether a pump has power, and which way a valve
    /// points, with version 16, where every pump says; which lines carry gas with the list of gases.
    /// </summary>
    private static KnownPipeFacts KnownFacts(SnapshotDocument snapshot) =>
        (snapshot.Pumps is not null ? KnownPipeFacts.PumpDirection : KnownPipeFacts.None)
        | (KnowsPumpPowerAndValves(snapshot) ? KnownPipeFacts.PumpPowerAndValveDirection : KnownPipeFacts.None)
        | (snapshot.Gases is not null ? KnownPipeFacts.Gases : KnownPipeFacts.None);

    /// <summary>
    /// Whether the snapshot was read with pump power and valve direction (version 16): every pump says whether it has
    /// power. Without pumps, the valves tell: one read before then says nothing about where it points.
    /// </summary>
    private static bool KnowsPumpPowerAndValves(SnapshotDocument snapshot)
    {
        List<BuildableDocument> pumps = [.. snapshot.Buildables.Where(buildable => GameClasses.IsPump(buildable.ClassName))];
        return pumps.Count > 0
            ? pumps.All(pump => pump.HasPowerConnection is not null)
            : snapshot.Buildables.Where(buildable => GameClasses.IsValve(buildable.ClassName)).All(valve => valve.PumpsInto is not null);
    }

    /// <summary>A design risk's number as the player reads it: a rate in m³/min, or a count.</summary>
    private static DesignRiskNumber ToResponse(Domain.Pipes.DesignRiskNumber number) => number switch
    {
        { PerMinute: { } rate } => new DesignRiskNumber(number.Name, rate.ToDouble(), "m³/min"),
        { Count: { } count } => new DesignRiskNumber(number.Name, count, "pieces"),
        { Metres: { } metres } => new DesignRiskNumber(number.Name, Math.Round(metres, 1), "m"),
        _ => throw new ArgumentOutOfRangeException(nameof(number), number, "A number with neither a rate nor a count."),
    };

    private static DesignRiskPosition? PositionOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : piece.Position) is { } at
            ? new DesignRiskPosition(at.X / CentimetresPerMetre, at.Y / CentimetresPerMetre, at.Z / CentimetresPerMetre)
            : null;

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
        // The save stores a valve's limit per second: 50 m³/min typed in the game is 0.833 (#131's test world).
        piece.FlowLimit is { } perSecond ? Rate.PerMinute(perSecond * SecondsPerMinute) : null,
        carriesGas,
        piece.Curve is { Count: > 0 },
        piece.Kind == LogisticsKind.FluidBuffer && piece.Position is { } at
            ? (at.Z / CentimetresPerMetre) + (piece.ClassName == IndustrialBuffer ? IndustrialBufferMetres : BufferMetres)
            : null,
        piece.ClassName.StartsWith(Mk2Pipe, StringComparison.Ordinal),
        piece.Curve is { Count: > 0 } curve ? curve.Min(point => point.Location.Z) / CentimetresPerMetre : null);
}
