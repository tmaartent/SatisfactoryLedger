using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;
using SatisfactoryLedger.World.Domain.Tests;

using static SatisfactoryLedger.World.Domain.Tests.TestFlow;

namespace SatisfactoryLedger.World.Simulation.Tests;

public class RunningStartTests
{
    private const double Precision = 0.0001;

    private static readonly ItemId Ore = Items.IronOre;
    private static readonly ItemId Ingot = Items.IronIngot;

    private static FlowResult Sweep(TestFlow flow)
    {
        FlowNetwork network = flow.Network();
        return SteadyState.Of(network, start: RunningStart.Of(network));
    }

    [Fact]
    [Trait("Rule", "BR-A1")]
    public void The_running_start_of_a_line_is_the_most_that_can_flow_through_it()
    {
        FlowNetwork network = new TestFlow()
            .Provider("miner", Ore, 60).Belt("ore").Machine("smelter", Ore, 30, Ingot, 30).Belt("ingots").Sink("sink")
            .Connect("miner", "ore", "smelter", "ingots", "sink")
            .Network();

        IReadOnlyList<IReadOnlyDictionary<ItemId, double>> start = RunningStart.Of(network);

        Assert.Equal(30, start[0][Ore], Precision);
        Assert.Equal(30, start[3][Ingot], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A7")]
    public void The_running_start_sends_nothing_into_a_full_container()
    {
        FlowNetwork network = new TestFlow()
            .Provider("miner", Ore, 60).Belt("ore")
            .Inventory("container", Inventory.OfSlots(1, new Dictionary<ItemId, decimal> { [Ore] = 100 }, new Dictionary<ItemId, int> { [Ore] = 100 }))
            .Connect("miner", "ore", "container")
            .Network();

        Assert.Empty(RunningStart.Of(network)[1]);
    }

    [Fact]
    [Trait("Rule", "BR-A2")]
    public void The_running_start_takes_no_more_from_a_provider_than_it_offers()
    {
        FlowNetwork network = new TestFlow()
            .Provider("miner", Ore, 20).Belt("ore").Machine("smelter", Ore, 30, Ingot, 30).Belt("ingots").Sink("sink")
            .Connect("miner", "ore", "smelter", "ingots", "sink")
            .Network();

        Assert.Equal(20, RunningStart.Of(network)[0][Ore], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A3")]
    public void The_running_start_puts_no_more_on_a_belt_than_it_carries()
    {
        FlowNetwork network = new TestFlow()
            .Provider("miner", Ore, 60).Belt("ore", capacity: 10).Machine("smelter", Ore, 30, Ingot, 30).Belt("ingots").Sink("sink")
            .Connect("miner", "ore", "smelter", "ingots", "sink")
            .Network();

        Assert.Equal(10, RunningStart.Of(network)[1][Ore], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A3")]
    public void The_running_start_holds_a_machine_whose_product_has_no_line_of_its_form_at_nothing()
    {
        FlowNetwork network = new TestFlow()
            .Fluid(Water)
            .Provider("miner", Ore, 60).Belt("ore")
            .Machine("washer", [(Ore, 30)], [(Ingot, 30), (Water, 30)]).Belt("ingots").Sink("sink")
            .Connect("miner", "ore", "washer", "ingots", "sink")
            .Network();

        Assert.Empty(RunningStart.Of(network)[0]);
    }

    [Fact]
    [Trait("Rule", "BR-A4")]
    public void The_running_start_sends_an_item_only_to_the_outputs_a_smart_splitters_rules_name()
    {
        FlowNetwork network = new TestFlow()
            .Provider("miner", Ore, 60).Belt("ore")
            .SmartSplitter("splitter", new SortRule(0, SortRuleKind.Item, Ingot), new SortRule(1, SortRuleKind.Any))
            .Belt("ingot output").Belt("any output").Sink("ingot sink").Sink("any sink")
            .Connect("miner", "ore", "splitter")
            .ConnectPort("splitter", 0, "ingot output")
            .ConnectPort("splitter", 1, "any output")
            .Connect("ingot output", "ingot sink")
            .Connect("any output", "any sink")
            .Network();

        IReadOnlyList<IReadOnlyDictionary<ItemId, double>> start = RunningStart.Of(network);

        Assert.Empty(start[2]);
        Assert.Equal(60, start[3][Ore], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A9")]
    public void The_running_start_takes_from_a_source_of_unknown_rate_only_what_the_machines_it_reaches_ask()
    {
        FlowNetwork network = new TestFlow()
            .UnknownSource("station", (Ore, 1000)).Belt("ore").Splitter("splitter")
            .Belt("to smelter").Machine("smelter", Ore, 30, Ingot, 30).Belt("ingots").Sink("ingot sink")
            .Belt("to sink").Sink("ore sink")
            .Connect("station", "ore", "splitter", "to smelter", "smelter", "ingots", "ingot sink")
            .Connect("splitter", "to sink", "ore sink")
            .Network();

        Assert.Equal(30, RunningStart.Of(network)[0][Ore], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void The_running_start_brings_a_drone_port_whose_rate_is_known_no_more_fuel_than_its_drones_burn()
    {
        ItemId fuel = ItemId.Of("Desc_PackagedRocketFuel_C");
        FlowNetwork network = new TestFlow()
            .Provider("fuel supply", fuel, 60).Belt("fuel").LoadingStationBurning("port", fuel, perMinute: 5)
            .Connect("fuel supply", "fuel", "port")
            .Network();

        Assert.Equal(5, RunningStart.Of(network)[0][fuel], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A17")]
    public void The_running_start_runs_a_machine_on_the_stock_of_an_input_nothing_brings()
    {
        FlowNetwork network = new TestFlow()
            .MachineOnStock("smelter", [(Ore, 30)], [(Ingot, 30)], Ore).Belt("ingots").Sink("sink")
            .Connect("smelter", "ingots", "sink")
            .Network();

        Assert.Equal(30, RunningStart.Of(network)[0][Ingot], Precision);
    }

    [Fact]
    [Trait("Rule", "BR-W10")]
    public void The_running_start_brings_nothing_to_a_machine_without_a_known_recipe()
    {
        FlowNetwork network = new TestFlow()
            .Provider("miner", Ore, 60).Belt("ore").Machine("unknown", [], [])
            .Connect("miner", "ore", "unknown")
            .Network();

        Assert.Empty(RunningStart.Of(network)[0]);
    }

    private static readonly ItemId Water = ItemId.Of("Desc_Water_C");
    private static readonly ItemId Nitrogen = ItemId.Of("Desc_NitrogenGas_C");
    private static readonly ItemId NitricAcid = ItemId.Of("Desc_NitricAcid_C");
    private static readonly ItemId NonFissile = ItemId.Of("Desc_NonFissibleUranium_C");
    private static readonly ItemId Waste = ItemId.Of("Desc_NuclearWaste_C");

    private static TestFlow NitricAcidLoopWhereOnlyTheNonFissileBlenderGivesBackWater(double waterBack) => new TestFlow()
        .Fluid(Water).Fluid(Nitrogen).Fluid(NitricAcid)
        .Provider("nitrogen well", Nitrogen, 10).Provider("waste", Waste, 10)
        .Pipe("nitrogen").Pipe("water").Pipe("acid").Belt("waste belt").Belt("product")
        .Machine("acid blender", [(Nitrogen, 10), (Water, 10)], [(NitricAcid, 10)])
        .Machine("non-fissile blender", [(NitricAcid, 10), (Waste, 10)], [(NonFissile, 10), (Water, waterBack)])
        .Sink("sink")
        .Connect("nitrogen well", "nitrogen", "acid blender", "acid", "non-fissile blender", "water", "acid blender")
        .Connect("waste", "waste belt", "non-fissile blender", "product", "sink");

    [Fact]
    public void A_loop_that_gives_back_all_it_needs_keeps_running_at_100_percent()
    {
        Assert.Equal(1.0, Sweep(NitricAcidLoopWhereOnlyTheNonFissileBlenderGivesBackWater(waterBack: 10)).Machine(Id("acid blender")).Utilisation, Precision);
    }

    [Fact]
    public void A_loop_that_gives_back_too_little_winds_down()
    {
        Assert.Equal(0, Sweep(NitricAcidLoopWhereOnlyTheNonFissileBlenderGivesBackWater(waterBack: 5)).Machine(Id("acid blender")).Utilisation, 0.001);
    }

    private static readonly ItemId Ficsonium = ItemId.Of("Desc_Ficsonium_C");
    private static readonly ItemId DarkMatterResidue = ItemId.Of("Desc_DarkEnergy_C");
    private static readonly ItemId PlutoniumWaste = ItemId.Of("Desc_PlutoniumWaste_C");
    private static readonly ItemId FicsoniumRod = ItemId.Of("Desc_FicsoniumFuelRod_C");

    [Fact]
    public void An_encoder_and_a_collider_that_feed_each_other_run_at_100_percent()
    {
        FlowResult result = Sweep(new TestFlow()
            .Fluid(DarkMatterResidue)
            .Provider("converter", DarkMatterResidue, 60).Pipe("converter pipe")
            .Provider("waste", PlutoniumWaste, 6).Belt("waste belt")
            .Machine("encoder", [(Ficsonium, 6)], [(FicsoniumRod, 3), (DarkMatterResidue, 60)]).Pipe("encoder pipe")
            .PipeNetwork("residue network")
            .Pipe("collider pipe")
            .Machine("collider", [(DarkMatterResidue, 120), (PlutoniumWaste, 6)], [(Ficsonium, 6)]).Belt("ficsonium")
            .Belt("rods").Sink("plant")
            .Connect("converter", "converter pipe", "residue network", "collider pipe", "collider", "ficsonium", "encoder", "encoder pipe", "residue network")
            .Connect("waste", "waste belt", "collider")
            .Connect("encoder", "rods", "plant"));

        Assert.Equal(1.0, result.Machine(Id("encoder")).Utilisation, Precision);
        Assert.Equal(1.0, result.Machine(Id("collider")).Utilisation, Precision);
    }
}
