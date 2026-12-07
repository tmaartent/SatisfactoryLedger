using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

/// <summary>
/// The pipe test world (Fixtures/PipeTestWorld.sav, #131): each pipe design risk built once wrong and once right, each
/// as its own pipe network beside a sign naming it ("6 Wrong", "6 Right"). The snapshot never carries signs; only the
/// tests read them from the save, to find a build's network.
/// </summary>
internal static class PipeTestWorld
{
    /// <summary>How near a sign must stand to a network's pieces to name it, in metres, as the retired pipe probe had it.</summary>
    private const double SignReach = 25;

    private const double CentimetresPerMetre = 100;

    private static readonly Lazy<SavedWorld> Saved = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/PipeTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    /// <summary>
    /// The test world's catalog and the recipes the pipe test world's refineries run, as the Docs file has them (fluids
    /// in m³): a refinery's main product decides which of its outputs is secondary.
    /// </summary>
    private static readonly CatalogCopy Catalog = TestWorldSnapshot.Catalog with
    {
        Recipes =
        [
            .. TestWorldSnapshot.Catalog.Recipes,
            new("Recipe_Plastic_C", "Build_OilRefinery_C", 6, [new("Desc_LiquidOil_C", 3)], [new("Desc_Plastic_C", 2), new("Desc_HeavyOilResidue_C", 1)]),
            new("Recipe_Alternate_HeavyOilResidue_C", "Build_OilRefinery_C", 6, [new("Desc_LiquidOil_C", 3)], [new("Desc_HeavyOilResidue_C", 4), new("Desc_PolymerResin_C", 2)]),
            new("Recipe_ResidualFuel_C", "Build_OilRefinery_C", 6, [new("Desc_HeavyOilResidue_C", 6)], [new("Desc_LiquidFuel_C", 4)]),
            new("Recipe_PetroleumCoke_C", "Build_OilRefinery_C", 6, [new("Desc_HeavyOilResidue_C", 4)], [new("Desc_PetroleumCoke_C", 12)]),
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

    /// <summary>Stored and read back, as the database does with it.</summary>
    public static SnapshotDocument Document => LazyDocument.Value;

    /// <summary>The pieces of the network the sign with exactly this text stands nearest to, within 25 m.</summary>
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

    /// <summary>The pieces of every network a sign with exactly this text stands within 25 m of: one build can be two networks.</summary>
    public static IReadOnlySet<string> Networks(string sign)
    {
        SavedSign named = Assert.Single(Saved.Value.Signs, saved => saved.Text == sign);
        Dictionary<string, BuildableDocument> byId = Document.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        return Document.PipeNetworks()
            .Where(network => PointsOf(network, byId).Min(point => Distance(point, named.Position)) <= SignReach)
            .SelectMany(network => network)
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Where a network stands: its pieces, and the buildings at its pipes' ends, as the retired pipe probe measured.</summary>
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
