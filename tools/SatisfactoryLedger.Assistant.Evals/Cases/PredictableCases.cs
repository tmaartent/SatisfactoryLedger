using SatisfactoryLedger.Assistant.Explaining;

using static SatisfactoryLedger.Assistant.Evals.Cases.EvalCatalog;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// One predictable case per cause term (ADR-0035), each a small world built in code whose analysis is set by hand, so
/// its trace gives that cause and no other: iron ore to ingots, plates, rods and screws, as far as each needs.
/// </summary>
internal static class PredictableCases
{
    private const string Smelter = "Build_SmelterMk1_C";
    private const string Constructor = "Build_ConstructorMk1_C";
    private const string Assembler = "Build_AssemblerMk1_C";
    private const string Packager = "Build_Packager_C";
    private const string IngotRecipe = "Recipe_IngotIron_C";
    private const string PlateRecipe = "Recipe_IronPlate_C";
    private const string RodRecipe = "Recipe_IronRod_C";

    public static IReadOnlyList<EvalCase> All { get; } =
    [
        Upstream(
            "too few producers",
            "A Smelter clocked at 50% runs at full speed and still makes too few Iron Ingot for the Constructor after it.",
            () => new SmallWorld("Too few producers")
                .Machine("smelter", Smelter, IngotRecipe, clockPercent: 50).Belt("ingots").Machine("plates", Constructor, PlateRecipe)
                .Line("smelter", "ingots", "plates")
                .Running("smelter").Starved("plates", IronIngot, 0.5).Into("ingots", IronIngot, 15),
            Constructor,
            PlateRecipe,
            IronIngot),
        Upstream(
            "bottleneck",
            "A Conveyor Belt Mk.1 carries less Iron Ingot than the overclocked Smelter offers the Constructor.",
            () => new SmallWorld("Bottleneck")
                .Machine("smelter", Smelter, IngotRecipe, clockPercent: 250).Belt("ingots").Machine("plates", Constructor, PlateRecipe, clockPercent: 250)
                .Line("smelter", "ingots", "plates")
                .Blocked("smelter", IronIngot, 0.8).Bottleneck("ingots", 60, 15).Starved("plates", IronIngot, 0.8).Into("ingots", IronIngot, 60),
            Constructor,
            PlateRecipe,
            IronIngot),
        Upstream(
            "source at its limit",
            "A Miner Mk.1 on an impure node gives all it can, half the Iron Ore an overclocked Smelter needs.",
            () => new SmallWorld("Source at its limit")
                .Miner("miner", "BP_ResourceNodeImpure").Belt("ore").Machine("smelter", Smelter, IngotRecipe, clockPercent: 200)
                .Line("miner", "ore", "smelter")
                .Starved("smelter", OreIron, 0.5).Into("ore", OreIron, 30),
            Smelter,
            IngotRecipe,
            OreIron),
        Upstream(
            "taken by others",
            "A splitter sends half the Smelter's Iron Ingot to an Iron Rod Constructor, so the Iron Plate Constructor gets half.",
            () => new SmallWorld("Taken by others")
                .Machine("smelter", Smelter, IngotRecipe).Belt("ingots").Splitter("split")
                .Belt("to plates").Machine("plates", Constructor, PlateRecipe).Belt("to rods").Machine("rods", Constructor, RodRecipe)
                .Line("smelter", "ingots", "split", "to plates", "plates").Line("split", "to rods", "rods")
                .Running("smelter").Starved("plates", IronIngot, 0.5).Running("rods")
                .Into("ingots", IronIngot, 30).Into("split", IronIngot, 30).Into("to plates", IronIngot, 15).Into("to rods", IronIngot, 15),
            Constructor,
            PlateRecipe,
            IronIngot),
        Upstream(
            "producer output blocked",
            "A Packager unpacks water, but its Water has no pipe out, so it makes no Empty Canister for the Packager that packages fuel.",
            () => new SmallWorld("Producer output blocked")
                .Machine("unpack", Packager, "Recipe_UnpackageWater_C").Belt("canisters").Machine("pack", Packager, "Recipe_Fuel_C")
                .Line("unpack", "canisters", "pack")
                .Blocked("unpack", "Desc_Water_C", 0).Starved("pack", EmptyCanister, 0),
            Packager,
            "Recipe_Fuel_C",
            EmptyCanister),
        Upstream(
            "unknown supply",
            "A Storage Container with nothing on its way in feeds the Constructor: the save doesn't say what it supplies.",
            () => new SmallWorld("Unknown supply")
                .Container("box", IronIngot, 200).Belt("ingots").Machine("plates", Constructor, PlateRecipe)
                .Line("box", "ingots", "plates")
                .Starved("plates", IronIngot, 0.5).Into("ingots", IronIngot, 15),
            Constructor,
            PlateRecipe,
            IronIngot),
        Upstream(
            "nothing brings it",
            "The belt into the Constructor starts at nothing.",
            () => new SmallWorld("Nothing brings it")
                .Belt("loose end").Machine("plates", Constructor, PlateRecipe)
                .Line("loose end", "plates")
                .Starved("plates", IronIngot, 0),
            Constructor,
            PlateRecipe,
            IronIngot),
        Upstream(
            "without a recipe",
            "The Smelter before the Constructor has no recipe set.",
            () => new SmallWorld("Without a recipe")
                .Machine("smelter", Smelter, null).Belt("ingots").Machine("plates", Constructor, PlateRecipe)
                .Line("smelter", "ingots", "plates")
                .Starved("plates", IronIngot, 0),
            Constructor,
            PlateRecipe,
            IronIngot),
        Upstream(
            "unclear",
            "The Miner Mk.1 offers more Iron Ore than the Smelter gets, and nothing on the way explains it.",
            () => new SmallWorld("Unclear")
                .Miner("miner", "BP_ResourceNodeNormal").Belt("ore").Machine("smelter", Smelter, IngotRecipe)
                .Line("miner", "ore", "smelter")
                .Starved("smelter", OreIron, 0.5).Into("ore", OreIron, 15).Unused("miner", OreIron, 60, 15),
            Smelter,
            IngotRecipe,
            OreIron),
        Downstream(
            "too few consumers",
            "One Iron Rod Constructor takes half the Iron Ingot the Smelter makes.",
            () => new SmallWorld("Too few consumers")
                .Machine("smelter", Smelter, IngotRecipe).Belt("ingots").Machine("rods", Constructor, RodRecipe)
                .Line("smelter", "ingots", "rods")
                .Blocked("smelter", IronIngot, 0.5).Running("rods").Into("ingots", IronIngot, 15),
            Smelter,
            IngotRecipe,
            IronIngot),
        Downstream(
            "supplied by others",
            "A merger joins two Smelters onto one Constructor, which takes half its Iron Ingot from the Smelter that runs at full speed.",
            () => new SmallWorld("Supplied by others")
                .Machine("smelter a", Smelter, IngotRecipe).Belt("a").Machine("smelter b", Smelter, IngotRecipe).Belt("b")
                .Merger("merge").Belt("ingots").Machine("plates", Constructor, PlateRecipe)
                .Line("smelter a", "a", "merge", "ingots", "plates").Line("smelter b", "b", "merge")
                .Blocked("smelter a", IronIngot, 0.5).Running("smelter b").Running("plates")
                .Into("a", IronIngot, 15).Into("b", IronIngot, 15).Into("merge", IronIngot, 30).Into("ingots", IronIngot, 30),
            Smelter,
            IngotRecipe,
            IronIngot),
        Downstream(
            "consumer starved",
            "The Assembler taking the Constructor's Iron Plate gets no Screws, so it takes no more Iron Plate.",
            () => new SmallWorld("Consumer starved")
                .Machine("plates", Constructor, PlateRecipe).Belt("to assembler").Machine("assembler", Assembler, "Recipe_IronPlateReinforced_C")
                .Line("plates", "to assembler", "assembler")
                .Blocked("plates", IronPlate, 0).Starved("assembler", Screws, 0),
            Constructor,
            PlateRecipe,
            IronPlate),
        Downstream(
            "storage full",
            "The Smelter's belt ends in a full Storage Container.",
            () => new SmallWorld("Storage full")
                .Machine("smelter", Smelter, IngotRecipe).Belt("ingots").Container("box", IronIngot, ContainerSlots * 100)
                .Line("smelter", "ingots", "box")
                .Blocked("smelter", IronIngot, 0),
            Smelter,
            IngotRecipe,
            IronIngot),
        Downstream(
            "nowhere to go",
            "The Smelter's belt ends at nothing.",
            () => new SmallWorld("Nowhere to go")
                .Machine("smelter", Smelter, IngotRecipe).Belt("loose end")
                .Line("smelter", "loose end")
                .Blocked("smelter", IronIngot, 0),
            Smelter,
            IngotRecipe,
            IronIngot),
        Downstream(
            "no drone refuels here",
            "A Packager's Packaged Fuel goes to a Drone Port with it in its fuel slot, where no drone refuels.",
            () => new SmallWorld("No drone refuels here")
                .Machine("pack", Packager, "Recipe_Fuel_C").Belt("fuel").DronePortWithoutDrones("port", PackagedFuel)
                .Line("pack", "fuel", "port")
                .Blocked("pack", PackagedFuel, 0),
            Packager,
            "Recipe_Fuel_C",
            PackagedFuel),
    ];

    /// <summary>
    /// Cases whose finding has more than one start, each with a cause of its own: step 65's lessons, where one start was
    /// picked out of several, and their causes merged into one that no start says.
    /// </summary>
    public static IReadOnlyList<EvalCase> SeveralStarts { get; } =
    [
        new(
            "two starts",
            "An Assembler is short of two inputs: one Constructor at full speed makes too little Iron Plate, and its Screws come from a Storage Container the save doesn't say the supply of.",
            () => new SmallWorld("Two starts")
                .Machine("plates", Constructor, PlateRecipe).Belt("to assembler").Machine("assembler", Assembler, "Recipe_IronPlateReinforced_C")
                .Container("box", Screws, 500).Belt("screws")
                .Line("plates", "to assembler", "assembler").Line("box", "screws", "assembler")
                .Running("plates").Starved("assembler", (IronPlate, 2.0 / 3), (Screws, 2.0 / 3))
                .Into("to assembler", IronPlate, 20).Into("screws", Screws, 40)
                .Build(),
            Assembler,
            "Recipe_IronPlateReinforced_C",
            HeldBack.Starved,
            [new ExpectedStart("too few producers", Item(IronPlate)), new ExpectedStart("unknown supply", Item(Screws))]),
    ];

    private static EvalCase Upstream(string cause, string story, Func<SmallWorld> world, string building, string recipe, string item) =>
        new(cause, story, () => world().Build(), building, recipe, HeldBack.Starved, [new ExpectedStart(cause, Item(item))]);

    private static EvalCase Downstream(string cause, string story, Func<SmallWorld> world, string building, string recipe, string item) =>
        new(cause, story, () => world().Build(), building, recipe, HeldBack.OutputBlocked, [new ExpectedStart(cause, Item(item))]);
}
