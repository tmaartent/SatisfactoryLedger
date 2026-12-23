using SatisfactoryLedger.World.Domain.Flow.Objects;

using static SatisfactoryLedger.World.Domain.Tests.TestFlow;

namespace SatisfactoryLedger.World.Domain.Tests;

[Trait("Rule", "BR-A30")]
public class FuelBeltFlowTests
{
    private const int Precision = 3;
    private static readonly ItemId Coal = Items.Coal;

    private static double CouldBring(FlowResult result, ItemId fuel) => result.CouldBring[Id("station")].GetValueOrDefault(fuel);

    [Fact]
    public void A_station_whose_burn_reading_faded_to_nothing_could_still_get_what_its_belt_carries()
    {
        FlowResult result = new TestFlow()
            .UnknownSource("container", (Coal, 500)).Belt("fuel belt", 60).TruckStation("station", "fuel belt", Coal, burnReading: 0)
            .Connect("container", "fuel belt", "station")
            .Run();

        Assert.Equal(60, CouldBring(result, Coal), Precision);
        Assert.Equal(0, result.Flow(Id("fuel belt"), Id("station"), Coal), Precision);
    }

    [Fact]
    public void A_belt_could_bring_no_more_than_the_miner_puts_on_it()
    {
        FlowResult result = new TestFlow()
            .Provider("miner", Coal, 30).Belt("fuel belt", 60).TruckStation("station", "fuel belt", Coal, burnReading: 2)
            .Connect("miner", "fuel belt", "station")
            .Run();

        Assert.Equal(30, CouldBring(result, Coal), Precision);
    }

    [Fact]
    public void What_a_generator_on_the_line_burns_within_its_turn_at_the_splitter_cant_reach_the_station()
    {
        FlowResult result = new TestFlow()
            .UnknownSource("container", (Coal, 500)).Belt("line", 60).Splitter("split")
            .Belt("to generator").Machine("generator", [(Coal, 20)], [])
            .Belt("fuel belt").TruckStation("station", "fuel belt", Coal, burnReading: 0)
            .Connect("container", "line", "split", "to generator", "generator")
            .Connect("split", "fuel belt", "station")
            .Run();

        Assert.Equal(40, CouldBring(result, Coal), Precision);
        Assert.Equal(1, result.Machine(Id("generator")).Utilisation, Precision);
    }

    [Fact]
    public void A_splitter_gives_the_station_its_turn_beside_a_sink_that_takes_everything()
    {
        FlowResult result = new TestFlow()
            .UnknownSource("container", (Coal, 500)).Belt("line", 60).Splitter("split")
            .Belt("to sink").Sink("sink")
            .Belt("fuel belt").TruckStation("station", "fuel belt", Coal, burnReading: 0.0002)
            .Connect("container", "line", "split", "to sink", "sink")
            .Connect("split", "fuel belt", "station")
            .Run();

        Assert.Equal(30, CouldBring(result, Coal), Precision);
        Assert.Equal(0.0002, result.Flow(Id("fuel belt"), Id("station"), Coal), 6);
    }

    [Fact]
    public void A_smart_splitter_gives_the_station_its_turn_beside_a_sink_that_takes_everything()
    {
        FlowResult result = new TestFlow()
            .UnknownSource("container", (Coal, 500)).Belt("line", 60)
            .SmartSplitter("split", new SortRule(0, SortRuleKind.Any), new SortRule(1, SortRuleKind.Item, Coal))
            .Belt("to sink").Sink("sink")
            .Belt("fuel belt").TruckStation("station", "fuel belt", Coal, burnReading: 0.0002)
            .Connect("container", "line", "split").ConnectPort("split", 0, "to sink").Connect("to sink", "sink")
            .ConnectPort("split", 1, "fuel belt").Connect("fuel belt", "station")
            .Run();

        Assert.Equal(30, CouldBring(result, Coal), Precision);
    }

    [Fact]
    public void A_station_with_an_empty_slot_could_get_what_the_container_holds()
    {
        FlowResult result = new TestFlow()
            .UnknownSource("container", (Coal, 500)).Belt("fuel belt", 60).TruckStation("station", "fuel belt")
            .Connect("container", "fuel belt", "station")
            .Run();

        Assert.Equal(60, CouldBring(result, Coal), Precision);
    }

    [Fact]
    public void A_container_that_feeds_the_belt_through_other_containers_could_bring_what_the_belt_carries()
    {
        FlowResult result = new TestFlow()
            .UnknownSource("container", (Coal, 500)).Belt("second container", double.PositiveInfinity).Splitter("split")
            .Belt("fuel belt", 60).TruckStation("station", "fuel belt", Coal, burnReading: 0.0002)
            .Belt("other fuel belt", 60).TruckStation("other station", "other fuel belt", Coal, burnReading: 0.0002)
            .Connect("container", "second container", "split", "fuel belt", "station")
            .Connect("split", "other fuel belt", "other station")
            .Run();

        Assert.Equal(60, CouldBring(result, Coal), Precision);
        Assert.Equal(60, result.CouldBring[Id("other station")][Coal], Precision);
    }

    [Fact]
    public void A_belt_nothing_feeds_could_bring_nothing()
    {
        FlowResult result = new TestFlow()
            .Belt("fuel belt", 60).TruckStation("station", "fuel belt", Coal, burnReading: 0)
            .Connect("fuel belt", "station")
            .Run();

        Assert.Equal(0, CouldBring(result, Coal));
    }

    [Fact]
    public void Working_out_what_a_fuel_belt_could_bring_leaves_every_flow_as_it_was()
    {
        static TestFlow Line() => new TestFlow()
            .UnknownSource("container", (Coal, 500), (Items.IronOre, 500)).Belt("line", 60)
            .SmartSplitter("split", new SortRule(0, SortRuleKind.Item, Items.IronOre), new SortRule(1, SortRuleKind.Item, Coal))
            .Belt("to smelter").Machine("smelter", Items.IronOre, 30, Items.IronIngot, 30).Belt("ingots").Sink("sink")
            .Belt("fuel belt")
            .Connect("container", "line", "split").ConnectPort("split", 0, "to smelter").Connect("to smelter", "smelter", "ingots", "sink")
            .ConnectPort("split", 1, "fuel belt").Connect("fuel belt", "station");

        FlowResult marked = Line().TruckStation("station", "fuel belt", Coal, burnReading: 0).Run();
        FlowResult unmarked = Line().LoadingStationBurning("station", Coal, 0).Run();

        Assert.Equal(unmarked.Connections.Select(connection => connection.Items), marked.Connections.Select(connection => connection.Items));
        Assert.Equal(unmarked.Machine(Id("smelter")).Utilisation, marked.Machine(Id("smelter")).Utilisation);
        Assert.Empty(unmarked.CouldBring);
        Assert.Equal(30, CouldBring(marked, Coal), Precision);
    }
}
