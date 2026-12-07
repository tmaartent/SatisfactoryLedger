using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;
using SatisfactoryLedger.World.Domain.Tests;

using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

namespace SatisfactoryLedger.World.Simulation.Tests;

public class TestWorldFlowTests
{
    private const double Precision = 0.0001;

    private static readonly FlowResult Result = SteadyState.Of(Document.ToFlowNetwork());

    private static MachineState Machine(string id) => Result.Machine(BuildableId.Of(id));

    [Fact]
    [Trait("Rule", "BR-A10")]
    public void The_test_world_settles()
    {
        Assert.True(Result.Settled);
    }

    [Fact]
    [Trait("Rule", "BR-A1")]
    public void Constructor_C_is_underclocked_so_it_takes_less_than_both_smelters_make_and_runs_fully()
    {
        Assert.Equal(1, Machine(ConstructorC).Utilisation, Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A5")]
    public void Smelter_B_runs_fully_because_the_merger_takes_evenly_and_it_offers_less_than_its_share()
    {
        Assert.Equal(1, Machine(SmelterB).Utilisation, Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A11")]
    public void Smelter_A_gets_the_rest_of_what_constructor_C_takes_and_is_output_blocked()
    {
        MachineState smelterA = Machine(SmelterA);

        Assert.Equal(12.5 / 30, smelterA.Utilisation, Precision);
        Assert.Equal(MachineLimit.OutputBlocked, smelterA.Limit);
    }

    [Fact]
    [Trait("Rule", "BR-A13")]
    public void The_miner_delivers_only_what_the_smelters_make_room_for()
    {
        UnusedSupply miner = Assert.Single(Result.UnusedSupply, supply => supply.Provider == BuildableId.Of(Miner));

        Assert.Equal(60, miner.Offered, Precision);
        Assert.Equal(22.5, miner.Delivered, Precision);
    }

    [Fact]
    [Trait("Rule", "BR-A6")]
    [Trait("Rule", "BR-A9")]
    public void The_packager_gets_its_water_from_the_extractor_and_its_canisters_from_the_container()
    {
        UnusedSupply water = Assert.Single(Result.UnusedSupply, supply => supply.Provider == BuildableId.Of(WaterExtractor));
        UnknownSupply canisters = Assert.Single(Result.UnknownSupply);

        Assert.Equal(60, water.Delivered, Precision);
        Assert.Equal([Item("Desc_FluidCanister_C")], canisters.Delivered.Keys);
        Assert.Equal(1, Machine(Packager).Utilisation, Precision);
    }

    private static FlowNode Node(string name)
    {
        FlowNetwork network = Document.ToFlowNetwork();
        return network.Nodes[network.IndexOf[BuildableId.Of(Id(name))]];
    }

    [Fact]
    [Trait("Rule", "BR-A9")]
    public void An_unloading_freight_platform_is_a_source_with_the_stock_on_it()
    {
        var platform = Assert.IsType<FlowUnknownSource>(Node("Build_TrainDockingStation_C_2147427754"));

        Assert.Equal(7118, platform.Stock[Item("Desc_IronScrew_C")]);
    }

    [Fact]
    [Trait("Rule", "BR-A4")]
    public void The_smart_splitter_keeps_its_rules_through_the_snapshot()
    {
        var splitter = Assert.IsType<FlowSplitter>(Node("Build_ConveyorAttachmentSplitterSmart_C_2147286684"));

        Assert.Contains(new SortRule(1, SortRuleKind.Overflow), splitter.Rules!);
    }

    [Fact]
    [Trait("Rule", "BR-A4")]
    [Trait("Rule", "BR-A7")]
    public void Constructor_Cs_plates_go_to_the_container_and_only_the_overflow_to_the_sink()
    {
        BuildableId splitter = BuildableId.Of(Id("Build_ConveyorAttachmentSplitterSmart_C_2147286684"));

        Assert.Equal(0, Result.Flow(splitter, BuildableId.Of(Id("Build_ConveyorBeltMk1_C_2147281116")), Item("Desc_IronPlate_C")), Precision);
        Assert.True(Result.Flow(splitter, BuildableId.Of(BeltIntoContainer), Item("Desc_IronPlate_C")) > 0);
    }

    [Fact]
    [Trait("Rule", "BR-A5")]
    public void The_priority_merger_keeps_its_priorities_through_the_snapshot()
    {
        var merger = Assert.IsType<FlowMerger>(Node("Build_ConveyorAttachmentMergerPriority_C_2147471421"));

        Assert.Equal([2, 0, 0], merger.Priorities!);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void The_drone_port_burns_rocket_fuel()
    {
        var port = Assert.IsType<FlowUnknownSource>(Node("Build_DroneStation_C_2147399058"));

        Assert.Equal([Item("Desc_PackagedRocketFuel_C")], port.Burns!);
    }

    [Fact]
    [Trait("Rule", "BR-W8")]
    public void A_loading_freight_platform_takes_everything_like_a_consumer()
    {
        Assert.IsType<FlowSink>(Node("Build_TrainDockingStation_C_2147409101"));
    }
}
