using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// What the Catalog says about the cases' worlds: the rates a snapshot copies at import, and the in-game names the MCP
/// server reads from the API. Values and names as the game's Docs file has them (fluids in m³); only what the cases use.
/// The stored test worlds' analyses were computed with the same recipes, extractors and generators.
/// </summary>
internal static class EvalCatalog
{
    public const string OreIron = "Desc_OreIron_C";
    public const string IronIngot = "Desc_IronIngot_C";
    public const string IronPlate = "Desc_IronPlate_C";
    public const string IronRod = "Desc_IronRod_C";
    public const string Screws = "Desc_IronScrew_C";
    public const string ReinforcedIronPlate = "Desc_IronPlateReinforced_C";
    public const string PackagedFuel = "Desc_Fuel_C";
    public const string PackagedWater = "Desc_PackagedWater_C";
    public const string EmptyCanister = "Desc_FluidCanister_C";

    /// <summary>A Storage Container's slots, as the Docs file has them; an Iron Ingot stacks to 100.</summary>
    public const int ContainerSlots = 24;

    public static readonly IReadOnlyList<CatalogRecipe> Recipes =
    [
        Recipe("Recipe_IngotIron_C", "Build_SmelterMk1_C", 2, [(OreIron, 1)], [(IronIngot, 1)]),
        Recipe("Recipe_IronPlate_C", "Build_ConstructorMk1_C", 6, [(IronIngot, 3)], [(IronPlate, 2)]),
        Recipe("Recipe_IronRod_C", "Build_ConstructorMk1_C", 4, [(IronIngot, 1)], [(IronRod, 1)]),
        Recipe("Recipe_Screw_C", "Build_ConstructorMk1_C", 6, [(IronRod, 1)], [(Screws, 4)]),
        Recipe("Recipe_IronPlateReinforced_C", "Build_AssemblerMk1_C", 12, [(IronPlate, 6), (Screws, 12)], [(ReinforcedIronPlate, 1)]),
        Recipe("Recipe_Fuel_C", "Build_Packager_C", 3, [("Desc_LiquidFuel_C", 2), (EmptyCanister, 2)], [(PackagedFuel, 2)]),
        Recipe("Recipe_PackagedWater_C", "Build_Packager_C", 2, [("Desc_Water_C", 2), (EmptyCanister, 2)], [(PackagedWater, 2)]),
        Recipe("Recipe_UnpackageWater_C", "Build_Packager_C", 1, [(PackagedWater, 2)], [("Desc_Water_C", 2), (EmptyCanister, 2)]),
        Recipe("Recipe_UnpackageTurboFuel_C", "Build_Packager_C", 6, [("Desc_TurboFuel_C", 2)], [("Desc_LiquidTurboFuel_C", 2), (EmptyCanister, 2)]),
    ];

    /// <summary>Each recipe's in-game name, by its class name.</summary>
    public static readonly IReadOnlyDictionary<string, string> RecipeNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Recipe_IngotIron_C"] = "Iron Ingot",
        ["Recipe_IronPlate_C"] = "Iron Plate",
        ["Recipe_IronRod_C"] = "Iron Rod",
        ["Recipe_Screw_C"] = "Screws",
        ["Recipe_IronPlateReinforced_C"] = "Reinforced Iron Plate",
        ["Recipe_Fuel_C"] = "Packaged Fuel",
        ["Recipe_PackagedWater_C"] = "Packaged Water",
        ["Recipe_UnpackageWater_C"] = "Unpackage Water",
        ["Recipe_UnpackageTurboFuel_C"] = "Unpackage Turbofuel",
    };

    /// <summary>Each building's in-game name, by its class name: machines, logistics and the rest.</summary>
    public static readonly IReadOnlyDictionary<string, string> BuildingNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Build_SmelterMk1_C"] = "Smelter",
        ["Build_ConstructorMk1_C"] = "Constructor",
        ["Build_AssemblerMk1_C"] = "Assembler",
        ["Build_Packager_C"] = "Packager",
        ["Build_MinerMk1_C"] = "Miner Mk.1",
        ["Build_WaterPump_C"] = "Water Extractor",
        ["Build_ConveyorBeltMk1_C"] = "Conveyor Belt Mk.1",
        ["Build_ConveyorBeltMk2_C"] = "Conveyor Belt Mk.2",
        ["Build_ConveyorBeltMk6_C"] = "Conveyor Belt Mk.6",
        ["Build_ConveyorLiftMk1_C"] = "Conveyor Lift Mk.1",
        ["Build_ConveyorAttachmentSplitter_C"] = "Conveyor Splitter",
        ["Build_ConveyorAttachmentMerger_C"] = "Conveyor Merger",
        ["Build_StorageContainerMk1_C"] = "Storage Container",
        ["Build_StorageContainerMk2_C"] = "Industrial Storage Container",
        ["Build_PipeStorageTank_C"] = "Fluid Buffer",
        ["Build_Pipeline_C"] = "Pipeline Mk.1",
        ["Build_PipelineMK2_NoIndicator_C"] = "Clean Pipeline Mk.2",
        ["Build_PipelineJunction_Cross_C"] = "Pipeline Junction",
        ["Build_PipelinePumpMk2_C"] = "Pipeline Pump Mk.2",
        ["Build_TrainDockingStation_C"] = "Freight Platform",
        ["Build_DroneStation_C"] = "Drone Port",
        ["Build_ResourceSink_C"] = "AWESOME Sink",
        ["Build_GeneratorNuclear_C"] = "Nuclear Power Plant",
        ["Build_GeneratorCoal_C"] = "Coal-Powered Generator",
        ["Build_GeneratorFuel_C"] = "Fuel-Powered Generator",
    };

    /// <summary>The Catalog as a snapshot copies it at import.</summary>
    public static readonly CatalogCopy Catalog = new(
        Recipes,
        [new("Build_MinerMk1_C", 1, 1), new("Build_WaterPump_C", 2, 1)],
        [
            new("Build_ConveyorBeltMk1_C", 60), new("Build_ConveyorBeltMk2_C", 120), new("Build_ConveyorBeltMk6_C", 1200),
            new("Build_ConveyorLiftMk1_C", 60), new("Build_Pipeline_C", 300), new("Build_PipelineMK2_NoIndicator_C", 600),
        ],
        [
            new("BP_ResourceNode35", "resourceNode", OreIron, "normal"),
            new("BP_ResourceNodeImpure", "resourceNode", OreIron, "impure"),
            new("BP_ResourceNodeNormal", "resourceNode", OreIron, "normal"),
        ],
        [
            new(OreIron, "Iron Ore", false, StackSize: 100), new(IronIngot, "Iron Ingot", false, StackSize: 100),
            new(IronPlate, "Iron Plate", false, StackSize: 200), new(IronRod, "Iron Rod", false, StackSize: 200),
            new(Screws, "Screws", false, StackSize: 500), new(ReinforcedIronPlate, "Reinforced Iron Plate", false, StackSize: 100),
            new(PackagedFuel, "Packaged Fuel", false, StackSize: 100), new(PackagedWater, "Packaged Water", false, StackSize: 100),
            new(EmptyCanister, "Empty Canister", false, StackSize: 100),
            new("Desc_Water_C", "Water", true), new("Desc_LiquidOil_C", "Crude Oil", true), new("Desc_LiquidFuel_C", "Fuel", true),
            new("Desc_TurboFuel_C", "Packaged Turbofuel", false, StackSize: 100), new("Desc_LiquidTurboFuel_C", "Turbofuel", true),
            new("Desc_NuclearFuelRod_C", "Uranium Fuel Rod", false, StackSize: 50), new("Desc_NuclearWaste_C", "Uranium Waste", false, StackSize: 500),
            new("Desc_Coal_C", "Coal", false, StackSize: 100), new("Desc_CompactedCoal_C", "Compacted Coal", false, StackSize: 100),
        ],
        [
            new("Build_SmelterMk1_C", -250, -500, 250, 500, []), new("Build_ConstructorMk1_C", -400, -500, 400, 500, []),
            new("Build_AssemblerMk1_C", -500, -750, 500, 750, []),
        ],
        [
            new("Build_GeneratorNuclear_C", 2500, 1.6m, [new("Desc_NuclearFuelRod_C", 750_000, "Desc_Water_C", "Desc_NuclearWaste_C", 50)]),
            new("Build_GeneratorCoal_C", 75, 10, [new("Desc_Coal_C", 300, "Desc_Water_C", null, 0), new("Desc_CompactedCoal_C", 630, "Desc_Water_C", null, 0)]),
            new("Build_GeneratorFuel_C", 250, 0, [new("Desc_LiquidFuel_C", 750, null, null, 0), new("Desc_LiquidTurboFuel_C", 2000, null, null, 0)]),
        ],
        DronePorts: [new CatalogDronePort("Build_DroneStation_C", 24_000, 6, [new(PackagedFuel, 750)])],
        Storages:
        [
            new("Build_StorageContainerMk1_C", ContainerSlots, 0), new("Build_StorageContainerMk2_C", 48, 0),
            new("Build_TrainDockingStation_C", 48, 0), new("Build_PipeStorageTank_C", 0, 400),
        ],
        Pumps: [new("Build_PipelinePumpMk2_C", 50)]);

    /// <summary>An item's in-game name.</summary>
    public static string Item(string id) => Catalog.Items.First(item => item.Id == id).Name;

    private static CatalogRecipe Recipe(string id, string building, decimal seconds, (string Item, decimal Amount)[] inputs, (string Item, decimal Amount)[] outputs) =>
        new(id, building, seconds, [.. inputs.Select(input => new CatalogIngredient(input.Item, input.Amount))], [.. outputs.Select(output => new CatalogIngredient(output.Item, output.Amount))]);
}
