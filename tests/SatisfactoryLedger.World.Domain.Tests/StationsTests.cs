namespace SatisfactoryLedger.World.Domain.Tests;

public class StationsTests
{
    private static readonly ItemId Coal = ItemId.Of("Coal");
    private static readonly ItemId Ore = ItemId.Of("Ore");
    private static readonly BuildableId Stop = BuildableId.Of("station");
    private static readonly Logistics Last = new(BuildableId.Of("last"), LogisticsKind.Belt, null);
    private static readonly Logistics Sorter = new(BuildableId.Of("sorter"), LogisticsKind.Splitter, sortRules: [new SortRule(0, SortRuleKind.Item, Coal)]);

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void A_stop_with_fuel_only_in_its_slot_can_refuel()
    {
        Assert.True(new Stations(new WorldGraph([], [])).CanRefuel(new StationFuel([Coal], Belt: null)));
    }

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void A_stop_with_only_a_belt_bringing_fuel_can_refuel()
    {
        Assert.True(CanRefuel(WorldOf(Carrying("last", Coal), [])));
    }

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void A_stop_can_refuel_when_the_fuel_is_still_further_back_on_the_line()
    {
        Logistics before = Carrying("before", Coal);

        Assert.True(CanRefuel(WorldOf(Last, [before], new Connection(before.Id, Last.Id))));
    }

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void A_stop_can_refuel_when_the_fuel_is_behind_a_sorting_splitter()
    {
        Logistics before = Carrying("before", Coal);

        Assert.True(CanRefuel(WorldOf(Last, [before, Sorter], new Connection(before.Id, Sorter.Id), new Connection(Sorter.Id, Last.Id))));
    }

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void A_stop_can_refuel_when_a_container_on_the_line_holds_the_fuel()
    {
        Logistics container = Container(Coal);

        Assert.True(CanRefuel(WorldOf(Last, [container], new Connection(container.Id, Last.Id))));
    }

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void A_belt_with_nothing_on_its_line_brings_no_fuel()
    {
        Assert.False(CanRefuel(WorldOf(Last, [])));
    }

    [Fact]
    [Trait("Rule", "BR-A30")]
    public void What_another_belt_brings_as_cargo_is_no_fuel()
    {
        Logistics cargo = Carrying("cargo", Coal);

        Assert.False(CanRefuel(WorldOf(Last, [cargo], new Connection(cargo.Id, Stop))));
    }

    [Fact]
    public void The_belts_of_a_truck_station_bring_what_lies_on_their_whole_line()
    {
        Logistics before = Carrying("before", Ore);

        Assert.Equal([Ore], BeltsBring(WorldOf(Last, [before], new Connection(before.Id, Last.Id))));
    }

    [Fact]
    public void The_fuel_of_a_truck_station_is_not_its_cargo_on_whichever_belt_it_comes()
    {
        Logistics mixed = Carrying("mixed", Coal, Ore);

        Assert.Equal([Ore], BeltsBring(WorldOf(Carrying("last", Coal), [mixed], new Connection(mixed.Id, Stop))));
    }

    [Fact]
    public void What_waits_before_a_sorting_splitter_is_not_brought_to_a_truck_station()
    {
        Logistics before = Carrying("before", Ore);

        Assert.Empty(BeltsBring(WorldOf(Last, [before, Sorter], new Connection(before.Id, Sorter.Id), new Connection(Sorter.Id, Last.Id))));
    }

    [Fact]
    public void What_a_container_on_the_line_holds_is_not_brought_to_a_truck_station()
    {
        Logistics container = Container(Ore);

        Assert.Empty(BeltsBring(WorldOf(Last, [container], new Connection(container.Id, Last.Id))));
    }

    [Theory]
    [Trait("Rule", "BR-A30")]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void A_drone_port_can_refuel_with_fuel_in_its_slot_or_on_the_belt_into_its_fuel_input(bool inSlot, bool onTheBelt, bool canRefuel)
    {
        Logistics cargo = Carrying("cargo", Coal);
        WorldGraph world = WorldOf(onTheBelt ? Carrying("last", Coal) : Last, [cargo], new Connection(cargo.Id, Stop));

        Assert.Equal(canRefuel, new Stations(world).CanRefuel(new StationFuel(inSlot ? [Coal] : [], Last.Id)));
    }

    [Fact]
    public void What_comes_on_the_fuel_input_of_a_drone_port_is_not_its_cargo()
    {
        Logistics cargo = Carrying("cargo", Ore);

        Assert.Equal([Ore], BeltsBringToThePort(WorldOf(Carrying("last", Coal), [cargo], new Connection(cargo.Id, Stop))));
    }

    [Fact]
    public void A_drone_port_with_the_same_fuel_on_both_inputs_has_it_as_cargo_too()
    {
        Logistics cargo = Carrying("cargo", Coal);

        Assert.Equal([Coal], BeltsBringToThePort(WorldOf(Carrying("last", Coal), [cargo], new Connection(cargo.Id, Stop))));
    }

    [Fact]
    public void A_drone_port_with_only_its_fuel_input_connected_gets_no_cargo()
    {
        Assert.Empty(BeltsBringToThePort(WorldOf(Carrying("last", Coal), [])));
    }

    [Fact]
    public void What_waits_before_a_sorting_splitter_is_brought_to_a_drone_port()
    {
        Logistics cargo = new(BuildableId.Of("cargo"), LogisticsKind.Belt);
        Logistics before = Carrying("before", Ore);

        Assert.Equal([Ore], BeltsBringToThePort(WorldOf(
            Last,
            [cargo, Sorter, before],
            new Connection(before.Id, Sorter.Id),
            new Connection(Sorter.Id, cargo.Id),
            new Connection(cargo.Id, Stop))));
    }

    [Fact]
    public void What_a_container_on_the_line_holds_is_brought_to_a_drone_port()
    {
        Logistics cargo = new(BuildableId.Of("cargo"), LogisticsKind.Belt);
        Logistics container = Container(Ore);

        Assert.Equal([Ore], BeltsBringToThePort(WorldOf(
            Last, [cargo, container], new Connection(container.Id, cargo.Id), new Connection(cargo.Id, Stop))));
    }

    private static bool CanRefuel(WorldGraph world) => new Stations(world).CanRefuel(new StationFuel([], Last.Id));

    private static IReadOnlySet<ItemId> BeltsBring(WorldGraph world) => new Stations(world).BeltsBring(new Station.Truck(Stop));

    private static IReadOnlySet<ItemId> BeltsBringToThePort(WorldGraph world) => new Stations(world).BeltsBring(new Station.DronePort(Stop, new StationFuel([], Last.Id), ToSend: []));

    private static Logistics Carrying(string id, params ItemId[] items) =>
        new(BuildableId.Of(id), LogisticsKind.Belt, null) { Carrying = items.ToDictionary(item => item, _ => 1m) };

    private static Logistics Container(ItemId item) =>
        new(BuildableId.Of("container"), LogisticsKind.StorageContainer, stock: new Dictionary<ItemId, decimal> { [item] = 1000 });

    private static WorldGraph WorldOf(Logistics last, IReadOnlyList<Logistics> others, params Connection[] connections) =>
        new([new Consumer(Stop, new HashSet<ItemId> { Coal }), last, .. others], [new Connection(last.Id, Stop), .. connections]);
}
