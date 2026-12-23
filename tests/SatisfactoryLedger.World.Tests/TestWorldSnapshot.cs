using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

internal static class TestWorldSnapshot
{
    public static readonly CatalogRecipe IngotIron =
        new("Recipe_IngotIron_C", "Build_SmelterMk1_C", 2, [new("Desc_OreIron_C", 1)], [new("Desc_IronIngot_C", 1)]);

    public static readonly CatalogRecipe IronPlate =
        new("Recipe_IronPlate_C", "Build_ConstructorMk1_C", 6, [new("Desc_IronIngot_C", 3)], [new("Desc_IronPlate_C", 2)]);

    public static readonly CatalogRecipe IronRod =
        new("Recipe_IronRod_C", "Build_ConstructorMk1_C", 4, [new("Desc_IronIngot_C", 1)], [new("Desc_IronRod_C", 1)]);

    public static readonly CatalogRecipe PackagedWater =
        new("Recipe_PackagedWater_C", "Build_Packager_C", 2, [new("Desc_Water_C", 2), new("Desc_FluidCanister_C", 2)], [new("Desc_PackagedWater_C", 2)]);

    public static readonly CatalogRecipe UnpackageTurboFuel =
        new("Recipe_UnpackageTurboFuel_C", "Build_Packager_C", 6, [new("Desc_TurboFuel_C", 2)], [new("Desc_LiquidTurboFuel_C", 2), new("Desc_FluidCanister_C", 2)]);

    public static readonly CatalogVolume ConstructorVolume = new(-400, -500, 0, 400, 500, 1000, 0, 0, 0, 1, 0, 0, 0);

    public static readonly CatalogCopy Catalog = new(
        [IngotIron, IronPlate, IronRod, PackagedWater, UnpackageTurboFuel],
        [new("Build_MinerMk1_C", 1, 1), new("Build_WaterPump_C", 2, 1)],
        [
            new("Build_ConveyorBeltMk1_C", 60), new("Build_ConveyorBeltMk2_C", 120), new("Build_ConveyorBeltMk6_C", 1200),
            new("Build_ConveyorLiftMk1_C", 60), new("Build_Pipeline_C", 300), new("Build_PipelineMK2_NoIndicator_C", 600),
        ],
        [new("BP_ResourceNode35", "resourceNode", "Desc_OreIron_C", "normal")],
        [
            new("Desc_OreIron_C", "Iron Ore", false), new("Desc_IronIngot_C", "Iron Ingot", false),
            new("Desc_IronRod_C", "Iron Rod", false, StackSize: 100), new("Desc_IronPlate_C", "Iron Plate", false, StackSize: 200),
            new("Desc_Water_C", "Water", true), new("Desc_FluidCanister_C", "Empty Canister", false),
            new("Desc_LiquidOil_C", "Crude Oil", true),
            new("Desc_LiquidTurboFuel_C", "Turbofuel", true),
            new("Desc_NitrogenGas_C", "Nitrogen Gas", true, IsGas: true),
            new("Desc_Coal_C", "Coal", false, EnergyMegajoules: 300), new("Desc_CompactedCoal_C", "Compacted Coal", false, EnergyMegajoules: 630),
            new("Desc_PackagedIonizedFuel_C", "Packaged Ionized Fuel", false, EnergyMegajoules: 10_000),
        ],
        [
            new("Build_SmelterMk1_C", -250, -500, 250, 500, []), new("Build_ConstructorMk1_C", -400, -500, 400, 500, [ConstructorVolume]),
            new("Build_AssemblerMk1_C", -500, -750, 500, 750, []), new("Build_TrainStation_C", -800, -1700, 800, 1700, []),
        ],
        [
            new("Build_GeneratorNuclear_C", 2500, 1.6m,
                [new("Desc_NuclearFuelRod_C", 750_000, "Desc_Water_C", "Desc_NuclearWaste_C", 50)]),
            new("Build_GeneratorCoal_C", 75, 10,
                [new("Desc_Coal_C", 300, "Desc_Water_C", null, 0), new("Desc_CompactedCoal_C", 630, "Desc_Water_C", null, 0)]),
            new("Build_GeneratorFuel_C", 250, 0,
                [new("Desc_LiquidFuel_C", 750, null, null, 0), new("Desc_LiquidTurboFuel_C", 2000, null, null, 0)]),
        ],
        Storages: [new("Build_StorageContainerMk2_C", 48, 0), new("Build_TrainDockingStation_C", 48, 0), new("Build_PipeStorageTank_C", 0, 400)],
        Pumps: [new("Build_PipelinePump_C", 20), new("Build_PipelinePumpMk2_C", 50)]);

    public static readonly SavedWorld Saved = Read();

    public static SnapshotDocument Document { get; } = Stored(Catalog);

    public static AnalysisDocument TestWorldAnalysis => LazyTestWorldAnalysis.Value;

    public static SnapshotDocument Stored(CatalogCopy catalog) => SnapshotDocument.FromJson(SnapshotDocument.Create(Saved, catalog).ToJson());

    public static SnapshotDocument WithGenerators { get; } = SnapshotDocument.FromJson(SnapshotDocument.Create(Read("Fixtures/Generators.sav"), Catalog).ToJson());

    public static AnalysisDocument WithGeneratorsAnalysis => LazyWithGeneratorsAnalysis.Value;

    public const string TestWorldAnalysisFixture = "Fixtures/TestWorldAnalysis.json";
    public const string WithGeneratorsAnalysisFixture = "Fixtures/WithGeneratorsAnalysis.json";

    public static readonly string NuclearPlant = Id("Build_GeneratorNuclear_C_2147427188");
    public static readonly string CoalGenerator = Id("Build_GeneratorCoal_C_2147408929");
    public static readonly string FuelGenerator = Id("Build_GeneratorFuel_C_2147379250");
    public static readonly string TurbofuelPackager = Id("Build_Packager_C_2147370289");

    public static string Id(string name) => $"Persistent_Level:PersistentLevel.{name}";

    public static readonly string BeltIntoContainer = Id("Build_ConveyorBeltMk1_C_2147276358");
    public static readonly string SmelterA = Id("Build_SmelterMk1_C_2147301226");
    public static readonly string SmelterB = Id("Build_SmelterMk1_C_2147301500");
    public static readonly string ConstructorC = Id("Build_ConstructorMk1_C_2147291547");
    public static readonly string Miner = Id("Build_MinerMk1_C_2147339296");
    public static readonly string WaterExtractor = Id("Build_WaterPump_C_2147271168");
    public static readonly string Packager = Id("Build_Packager_C_2147260704");

    private static readonly Lazy<AnalysisDocument> LazyTestWorldAnalysis = new(() => StoredAnalysis(TestWorldAnalysisFixture));
    private static readonly Lazy<AnalysisDocument> LazyWithGeneratorsAnalysis = new(() => StoredAnalysis(WithGeneratorsAnalysisFixture));

    private static AnalysisDocument StoredAnalysis(string fixture) =>
        File.Exists(fixture) ? AnalysisDocument.FromJson(File.ReadAllText(fixture)) : throw new FileNotFoundException(
            $"{fixture} is missing: run World.Simulation.Tests with REGENERATE_ANALYSIS_FIXTURES=1 to write it", fixture);

    private static SavedWorld Read(string fixture = "Fixtures/Development.sav")
    {
        using FileStream file = File.OpenRead(fixture);
        return SaveFileReader.Read(file);
    }

    public static SnapshotDocument Without(string id) => Document with
    {
        Buildables = [.. Document.Buildables.Where(buildable => buildable.Id != id)],
        Connections = [.. Document.Connections.Where(connection => connection.From != id && connection.To != id)],
    };

    public static ItemId Item(string id) => ItemId.Of(id);
}
