using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Pipes;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

internal static class PipeTestWorld
{
    private const double SignReach = 25;

    private const double CentimetresPerMetre = 100;

    private static readonly Lazy<SavedWorld> Saved = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/PipeTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    private static readonly CatalogRecipe NitrogenRecipe =
        new("Recipe_Test_NitrogenFromWater_C", "Build_OilRefinery_C", 6, [new("Desc_Water_C", 3)], [new(Nitrogen, 3)]);

    private static readonly CatalogCopy Catalog = TestWorldSnapshot.Catalog with
    {
        Recipes =
        [
            .. TestWorldSnapshot.Catalog.Recipes,
            new("Recipe_Plastic_C", "Build_OilRefinery_C", 6, [new("Desc_LiquidOil_C", 3)], [new("Desc_Plastic_C", 2), new("Desc_HeavyOilResidue_C", 1)]),
            new("Recipe_Alternate_HeavyOilResidue_C", "Build_OilRefinery_C", 6, [new("Desc_LiquidOil_C", 3)], [new("Desc_HeavyOilResidue_C", 4), new("Desc_PolymerResin_C", 2)]),
            new("Recipe_ResidualFuel_C", "Build_OilRefinery_C", 6, [new("Desc_HeavyOilResidue_C", 6)], [new("Desc_LiquidFuel_C", 4)]),
            new("Recipe_PetroleumCoke_C", "Build_OilRefinery_C", 6, [new("Desc_HeavyOilResidue_C", 4)], [new("Desc_PetroleumCoke_C", 12)]),
            NitrogenRecipe,
        ],
        Items =
        [
            .. TestWorldSnapshot.Catalog.Items,
            new("Desc_HeavyOilResidue_C", "Heavy Oil Residue", true),
            new("Desc_LiquidFuel_C", "Fuel", true),
            new("Desc_Plastic_C", "Plastic", false),
            new("Desc_PolymerResin_C", "Polymer Resin", false),
            new("Desc_PetroleumCoke_C", "Petroleum Coke", false),
        ],
    };

    private static readonly Lazy<SnapshotDocument> LazyDocument =
        new(() => SnapshotDocument.FromJson(SnapshotDocument.Create(Saved.Value, Catalog).ToJson()));

    public static SnapshotDocument Document => LazyDocument.Value;

    public static PipeResult ResultOf(SnapshotDocument snapshot) =>
        PipeResult.Compute(PipeLayoutDocument.From(snapshot));

    public static RiskReportResult<DesignRiskKind, DesignRiskOrder, PipeDesignRiskDocument> DesignRisksOf(SnapshotDocument snapshot) =>
        ResultOf(snapshot).DesignRisks;

    public static IReadOnlySet<string> Network(string sign)
    {
        SavedSign named = Assert.Single(Saved.Value.Signs, saved => saved.Text == sign);
        Dictionary<string, BuildableDocument> byId = Document.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        return Document.PipeNetworks()
            .Select(network => (Network: network, Metres: PointsOf(network, byId).Min(point => Distance(point, named.Position))))
            .Where(network => network.Metres <= SignReach)
            .OrderBy(network => network.Metres)
            .Select(network => network.Network)
            .First();
    }

    public static IReadOnlySet<string> Networks(string sign)
    {
        SavedSign named = Assert.Single(Saved.Value.Signs, saved => saved.Text == sign);
        Dictionary<string, BuildableDocument> byId = Document.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        return Document.PipeNetworks()
            .Where(network => PointsOf(network, byId).Min(point => Distance(point, named.Position)) <= SignReach)
            .SelectMany(network => network)
            .ToHashSet(StringComparer.Ordinal);
    }

    public const string Nitrogen = "Desc_NitrogenGas_C";

    public static SnapshotDocument EmptiedAndFed(string sign, params string[] fluids) =>
        EmptiedAndFedBy(sign, extractor => [.. fluids.Select((fluid, index) => extractor with { Id = $"{extractor.Id}_{index}", Resource = fluid, Node = null })]);

    public static SnapshotDocument EmptiedAndFedByAMachineMakingNitrogen(string sign)
    {
        SnapshotDocument fed = EmptiedAndFedBy(sign, extractor =>
            [extractor with { Id = $"{extractor.Id}_machine", Role = BuildableDocumentRole.Machine, ClassName = NitrogenRecipe.BuildingId, Recipe = NitrogenRecipe.Id, Resource = null, Node = null }]);
        return fed with { Recipes = [.. fed.Recipes, RecipeDocument.From(NitrogenRecipe)] };
    }

    private static SnapshotDocument EmptiedAndFedBy(string sign, Func<BuildableDocument, List<BuildableDocument>> feedersFor)
    {
        IReadOnlySet<string> network = Network(sign);
        Dictionary<string, BuildableDocument> byId = Document.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        List<ConnectionDocument> feeding =
        [
            .. Document.Connections.Where(connection => network.Contains(connection.To) && !network.Contains(connection.From)
                && byId[connection.From].Role is BuildableDocumentRole.Provider or BuildableDocumentRole.Machine),
        ];
        BuildableDocument extractor = Assert.Single(Document.Buildables, buildable => buildable.ClassName == "Build_WaterPump_C"
            && feeding.Any(connection => connection.From == buildable.Id));
        ConnectionDocument first = feeding.First(connection => connection.From == extractor.Id);
        List<BuildableDocument> feeders = feedersFor(extractor);

        return Document with
        {
            Fluids = [.. Document.Fluids, Nitrogen],
            Gases = [.. Document.Gases ?? [], Nitrogen],
            Buildables =
            [
                .. Document.Buildables.Where(buildable => !feeding.Any(connection => connection.From == buildable.Id))
                    .Select(buildable => network.Contains(buildable.Id) ? buildable with { Contents = null } : buildable),
                .. feeders,
            ],
            Connections =
            [
                .. Document.Connections.Where(connection => !feeding.Contains(connection)),
                .. feeders.Select(feeder => first with { From = feeder.Id }),
            ],
        };
    }

    private static IEnumerable<PositionDocument> PointsOf(IReadOnlySet<string> network, Dictionary<string, BuildableDocument> byId) =>
    [
        .. network.SelectMany(id => PointsOf(byId[id])),
        .. Document.Connections.Where(connection => network.Contains(connection.From) || network.Contains(connection.To))
            .Select(connection => network.Contains(connection.From) ? connection.To : connection.From)
            .Where(id => byId.TryGetValue(id, out BuildableDocument? building) && building.Kind != LogisticsKind.PipeNetwork)
            .Select(id => byId[id].Position).OfType<PositionDocument>(),
    ];

    private static IEnumerable<PositionDocument> PointsOf(BuildableDocument piece) =>
        piece.Curve is { Count: > 0 } curve ? curve.Select(point => point.Location) : piece.Position is { } at ? [at] : [];

    private static double Distance(PositionDocument point, SavedPosition sign) =>
        Math.Sqrt(Math.Pow(point.X - sign.X, 2) + Math.Pow(point.Y - sign.Y, 2) + Math.Pow(point.Z - sign.Z, 2)) / CentimetresPerMetre;
}
