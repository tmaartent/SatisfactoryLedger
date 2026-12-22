using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests;

public class StationCargoTests
{
    private static readonly ItemId Ore = ItemId.Of("Ore");
    private static readonly ItemId Plate = ItemId.Of("Plate");

    [Fact]
    public void A_station_that_unloads_gets_what_was_loaded_since_the_unload_before_it()
    {
        TruckStation first = Unloading("first");
        TruckStation second = Unloading("second");
        StationCargo cargo = CargoOf([Loading("ore in"), first, Loading("plate in"), second], [Belt("ore in", Ore), Belt("plate in", Plate)]);

        Assert.Equal([Ore], cargo.Of(first));
        Assert.Equal([Plate], cargo.Of(second));
    }

    [Fact]
    public void A_station_that_unloads_gets_everything_loaded_at_the_stops_in_a_row_before_it_also_past_the_last_stop()
    {
        TruckStation unloading = Unloading("out");
        StationCargo cargo = CargoOf([Loading("ore in"), unloading, Loading("plate in")], [Belt("ore in", Ore), Belt("plate in", Plate)]);

        Assert.Equivalent(new[] { Ore, Plate }, cargo.Of(unloading), strict: true);
    }

    [Fact]
    public void What_waits_before_a_sorting_splitter_is_not_taken_for_the_cargo()
    {
        TruckStation loading = Loading("in");
        var sorting = new Logistics(BuildableId.Of("sorting"), LogisticsKind.Splitter, null, sortRules: [new SortRule(0, SortRuleKind.Any, null)]);
        var before = new Logistics(BuildableId.Of("before"), LogisticsKind.Belt, null) { Carrying = new Dictionary<ItemId, decimal> { [Plate] = 1 } };
        var world = new WorldGraph(
            [new Consumer(loading.Id), sorting, before],
            [new Connection(before.Id, sorting.Id), new Connection(sorting.Id, loading.Id)]);

        Assert.Empty(new StationCargo(new VehiclePathLayout([], [loading], []), world).Of(loading));
    }

    private static TruckStation Loading(string name) =>
        new(BuildableId.Of(name), name, BuildableId.Of($"{name} node"), Unloads: false, Fluid: false, new PointInMetres(0, 0, 0));

    private static TruckStation Unloading(string name) => Loading(name) with { Unloads = true };

    private static (BuildableId Into, Logistics Belt) Belt(string into, ItemId item) =>
        (BuildableId.Of(into), new Logistics(BuildableId.Of($"{into} belt"), LogisticsKind.Belt, null) { Carrying = new Dictionary<ItemId, decimal> { [item] = 1 } });

    private static StationCargo CargoOf(IReadOnlyList<TruckStation> stops, IReadOnlyList<(BuildableId Into, Logistics Belt)> belts)
    {
        var vehicle = new Vehicle(BuildableId.Of("truck"), VehicleType.Truck, "truck", [.. stops.Select(stop => stop.DockingNode)]);
        var world = new WorldGraph(
            [.. stops.Where(stop => !stop.Unloads).Select(stop => new Consumer(stop.Id)), .. belts.Select(entry => entry.Belt)],
            belts.Select(entry => new Connection(entry.Belt.Id, entry.Into)));
        return new StationCargo(new VehiclePathLayout([], stops, [vehicle]), world);
    }
}
