using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests;

public class StationCargoTests
{
    private static readonly ItemId Ore = ItemId.Of("Ore");
    private static readonly ItemId Plate = ItemId.Of("Plate");
    private static readonly ItemId Coal = ItemId.Of("Coal");

    [Fact]
    public void A_station_that_unloads_gets_what_was_loaded_since_the_unload_before_it()
    {
        TruckStation first = Unloading("first");
        TruckStation second = Unloading("second");
        StationCargo cargo = CargoOf([Loading("ore in"), first, Loading("plate in"), second], new() { ["ore in"] = BeltsBring(Ore), ["plate in"] = BeltsBring(Plate) });

        Assert.Equal([Ore], cargo.Of(first));
        Assert.Equal([Plate], cargo.Of(second));
    }

    [Fact]
    public void A_station_that_unloads_gets_everything_loaded_at_the_stops_in_a_row_before_it_also_past_the_last_stop()
    {
        TruckStation unloading = Unloading("out");
        StationCargo cargo = CargoOf([Loading("ore in"), unloading, Loading("plate in")], new() { ["ore in"] = BeltsBring(Ore), ["plate in"] = BeltsBring(Plate) });

        Assert.Equivalent(new[] { Ore, Plate }, cargo.Of(unloading), strict: true);
    }

    [Fact]
    public void A_station_that_loads_gets_what_it_holds_and_what_its_belts_bring()
    {
        TruckStation loading = Loading("in");
        StationCargo cargo = CargoOf([loading], new() { ["in"] = BeltsBring(Ore) with { Stock = new Dictionary<ItemId, decimal> { [Plate] = 5, [Coal] = 0 } } });

        Assert.Equivalent(new[] { Ore, Plate }, cargo.Of(loading), strict: true);
    }

    [Fact]
    public void The_fuel_in_a_stations_slot_is_not_its_cargo()
    {
        TruckStation loading = Loading("in");
        StationCargo cargo = CargoOf([loading], new() { ["in"] = BeltsBring(Ore, Coal) with { InSlot = [Coal] } });

        Assert.Equal([Ore], cargo.Of(loading));
    }

    [Fact]
    public void The_fuel_every_refuelling_vehicle_burns_is_not_the_cargo_of_a_station_with_an_empty_slot()
    {
        TruckStation loading = Loading("in");
        var refuelling = new TruckStationRefuelling(new FuelBurn.Known(SharedKernel.Rate.Zero), Coal, EveryFuelKnown: true);
        var cargo = new StationCargo(
            new VehiclePathLayout([], [loading], []),
            new Dictionary<BuildableId, StationInTheFlow> { [loading.Id] = BeltsBring(Ore, Coal) },
            new Dictionary<BuildableId, TruckStationRefuelling> { [loading.Id] = refuelling });

        Assert.Equal([Ore], cargo.Of(loading));
    }

    [Fact]
    public void A_station_that_loads_but_is_not_in_the_flow_has_no_cargo()
    {
        TruckStation loading = Loading("in");

        Assert.Empty(CargoOf([loading], []).Of(loading));
    }

    private static TruckStation Loading(string name) =>
        new(BuildableId.Of(name), name, BuildableId.Of($"{name} node"), Unloads: false, Fluid: false, new PointInMetres(0, 0, 0));

    private static TruckStation Unloading(string name) => Loading(name) with { Unloads = true };

    private static StationInTheFlow BeltsBring(params ItemId[] items) => new(null, null, items.ToHashSet());

    private static StationCargo CargoOf(IReadOnlyList<TruckStation> stops, Dictionary<string, StationInTheFlow> inTheFlow)
    {
        var vehicle = new Vehicle(BuildableId.Of("truck"), VehicleType.Truck, "truck", [.. stops.Select(stop => stop.DockingNode)]);
        var layout = new VehiclePathLayout([], stops, [vehicle]);
        return new StationCargo(
            layout,
            inTheFlow.ToDictionary(entry => BuildableId.Of(entry.Key), entry => entry.Value),
            Refuelling.OfTruckStations(layout.Stations, layout.Vehicles));
    }
}
