using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A30")]
public class StationFuelTests
{
    private static readonly ItemId Coal = ItemId.Of("Coal");
    private static readonly BuildableId Station = BuildableId.Of("station");
    private static readonly Logistics Last = new(BuildableId.Of("last"), LogisticsKind.Belt, null);

    [Fact]
    public void A_stop_with_fuel_only_in_its_slot_can_refuel()
    {
        Assert.True(new StationFuel([Coal], Belt: null).CanRefuel(new WorldGraph([], [])));
    }

    [Fact]
    public void A_stop_with_only_a_belt_bringing_fuel_can_refuel()
    {
        Assert.True(new StationFuel([], Last.Id).CanRefuel(WorldOf(Carrying("last"), [])));
    }

    [Fact]
    public void A_stop_can_refuel_when_the_fuel_is_still_further_back_on_the_line()
    {
        Logistics before = Carrying("before");

        Assert.True(new StationFuel([], Last.Id).CanRefuel(WorldOf(Last, [before], new Connection(before.Id, Last.Id))));
    }

    [Fact]
    public void A_stop_can_refuel_when_the_fuel_is_behind_a_sorting_splitter()
    {
        Logistics before = Carrying("before");
        Logistics sorter = new(BuildableId.Of("sorter"), LogisticsKind.Splitter, sortRules: [new SortRule(0, SortRuleKind.Item, Coal)]);

        Assert.True(new StationFuel([], Last.Id).CanRefuel(
            WorldOf(Last, [before, sorter], new Connection(before.Id, sorter.Id), new Connection(sorter.Id, Last.Id))));
    }

    [Fact]
    public void A_stop_can_refuel_when_a_container_on_the_line_holds_the_fuel()
    {
        Logistics container = new(BuildableId.Of("container"), LogisticsKind.StorageContainer, stock: new Dictionary<ItemId, decimal> { [Coal] = 1000 });

        Assert.True(new StationFuel([], Last.Id).CanRefuel(WorldOf(Last, [container], new Connection(container.Id, Last.Id))));
    }

    [Fact]
    public void A_belt_with_nothing_on_its_line_brings_no_fuel()
    {
        Assert.False(new StationFuel([], Last.Id).CanRefuel(WorldOf(Last, [])));
    }

    [Fact]
    public void What_another_belt_brings_as_cargo_is_no_fuel()
    {
        Logistics cargo = Carrying("cargo");

        Assert.False(new StationFuel([], Last.Id).CanRefuel(WorldOf(Last, [cargo], new Connection(cargo.Id, Station))));
    }

    private static Logistics Carrying(string id) =>
        new(BuildableId.Of(id), LogisticsKind.Belt, null) { Carrying = new Dictionary<ItemId, decimal> { [Coal] = 1 } };

    private static WorldGraph WorldOf(Logistics last, IReadOnlyList<Logistics> others, params Connection[] connections) =>
        new([new Consumer(Station), last, .. others], [new Connection(last.Id, Station), .. connections]);
}
