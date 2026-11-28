using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// What the Catalog says about the cases' worlds: the rates a snapshot copies at import, as the game's Docs file has them
/// (fluids in m³), only what the cases use. The stored test worlds' analyses were computed with the same recipes,
/// extractors and generators. The names come from the Docs file itself (<see cref="GameNames"/>).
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
            new(OreIron, Name(OreIron), false, StackSize: 100),
            new(IronIngot, Name(IronIngot), false, StackSize: 100),
            new(IronPlate, Name(IronPlate), false, StackSize: 200),
            new(IronRod, Name(IronRod), false, StackSize: 200),
            new(Screws, Name(Screws), false, StackSize: 500),
            new(ReinforcedIronPlate, Name(ReinforcedIronPlate), false, StackSize: 100),
            new(PackagedFuel, Name(PackagedFuel), false, StackSize: 100),
            new(PackagedWater, Name(PackagedWater), false, StackSize: 100),
            new(EmptyCanister, Name(EmptyCanister), false, StackSize: 100),
            new("Desc_Water_C", Name("Desc_Water_C"), true),
            new("Desc_LiquidOil_C", Name("Desc_LiquidOil_C"), true),
            new("Desc_LiquidFuel_C", Name("Desc_LiquidFuel_C"), true),
            new("Desc_TurboFuel_C", Name("Desc_TurboFuel_C"), false, StackSize: 100),
            new("Desc_LiquidTurboFuel_C", Name("Desc_LiquidTurboFuel_C"), true),
            new("Desc_NuclearFuelRod_C", Name("Desc_NuclearFuelRod_C"), false, StackSize: 50),
            new("Desc_NuclearWaste_C", Name("Desc_NuclearWaste_C"), false, StackSize: 500),
            new("Desc_Coal_C", Name("Desc_Coal_C"), false, StackSize: 100),
            new("Desc_CompactedCoal_C", Name("Desc_CompactedCoal_C"), false, StackSize: 100),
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
    public static string Item(string id) => GameNames.Docs.Items[id];

    private static string Name(string item) => GameNames.Docs.Items[item];

    private static CatalogRecipe Recipe(string id, string building, decimal seconds, (string Item, decimal Amount)[] inputs, (string Item, decimal Amount)[] outputs) =>
        new(id, building, seconds, [.. inputs.Select(input => new CatalogIngredient(input.Item, input.Amount))], [.. outputs.Select(output => new CatalogIngredient(output.Item, output.Amount))]);
}
