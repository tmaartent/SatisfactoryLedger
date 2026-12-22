using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests;

public class RefuellingTests
{
    private static readonly DroneTripCost Cost = new(24_000, 6);
    private static readonly ItemId RocketFuel = ItemId.Of("Desc_PackagedRocketFuel_C");
    private static readonly BuildableId Home = BuildableId.Of("home");
    private static readonly BuildableId Hub = BuildableId.Of("hub");
    private static readonly BuildableId OtherHome = BuildableId.Of("other home");

    private static readonly DroneRoute Route = new(3_000, 300);
    private static readonly Rate RoutePerMinute = Rate.Of(5, 3);

    private static decimal? EnergyOf(ItemId fuel) => fuel == RocketFuel ? 7_200 : null;

    private static IReadOnlyDictionary<BuildableId, FuelBurn> FuelBurns(IEnumerable<Drone> drones, params BuildableId[] fuelled) =>
        Refuelling.OfDronePorts(drones, fuelled.ToDictionary(port => port, _ => RocketFuel), Cost, EnergyOf);

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_refuels_at_its_home_port_when_fuel_is_in_its_slot()
    {
        var burns = FuelBurns([new Drone(Home, Hub, Route)], Home);

        Assert.Equal(new FuelBurn.Known(RoutePerMinute), burns[Home]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_whose_home_port_has_no_fuel_refuels_at_the_port_it_is_paired_with()
    {
        var burns = FuelBurns([new Drone(Home, Hub, Route)], Hub);

        Assert.Equal(new Dictionary<BuildableId, FuelBurn> { [Hub] = new FuelBurn.Known(RoutePerMinute) }, burns);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_with_fuel_at_both_ports_refuels_at_home()
    {
        var burns = FuelBurns([new Drone(Home, Hub, Route)], Home, Hub);

        Assert.Equal(new FuelBurn.Known(RoutePerMinute), burns[Home]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_fuelled_port_where_every_drone_refuels_at_its_own_home_is_one_where_no_drone_refuels()
    {
        var burns = FuelBurns([new Drone(Home, Hub, Route), new Drone(OtherHome, Hub, Route)], Home, OtherHome, Hub);

        Assert.Equal(new FuelBurn.NoOneRefuels.NoDroneRefuels(), burns[Hub]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_fuelled_port_without_drones_is_one_where_no_drone_refuels()
    {
        var burns = FuelBurns([], Hub);

        Assert.Equal(new Dictionary<BuildableId, FuelBurn> { [Hub] = new FuelBurn.NoOneRefuels.NoDroneRefuels() }, burns);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_port_where_several_drones_refuel_burns_for_all_of_them()
    {
        var burns = FuelBurns([new Drone(Home, Hub, Route), new Drone(OtherHome, Hub, Route)], Hub);

        Assert.Equal(new FuelBurn.Known(RoutePerMinute * 2), burns[Hub]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_with_no_fuel_at_either_port_burns_nothing_the_save_can_tell()
    {
        Assert.Empty(FuelBurns([new Drone(Home, Hub, Route)]));
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_port_where_a_drone_without_a_recorded_trip_refuels_burns_an_unknown_rate()
    {
        var burns = FuelBurns([new Drone(Home, Hub, Route), new Drone(OtherHome, Hub, Route: null)], Hub);

        Assert.Equal(new FuelBurn.NotKnown(), burns[Hub]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_port_whose_fuel_the_catalog_has_no_energy_for_burns_an_unknown_rate()
    {
        var burns = Refuelling.OfDronePorts([new Drone(Home, Hub, Route)],
            new Dictionary<BuildableId, ItemId> { [Home] = ItemId.Of("Desc_IronPlate_C") }, Cost, EnergyOf);

        Assert.Equal(new FuelBurn.NotKnown(), burns[Home]);
    }

    private static readonly BuildableId Station = BuildableId.Of("station");
    private static readonly BuildableId Dock = BuildableId.Of("dock");
    private static readonly BuildableId OtherDock = BuildableId.Of("other dock");
    private static readonly BuildableId Truck = BuildableId.Of("truck");
    private static readonly BuildableId OtherTruck = BuildableId.Of("other truck");

    private static Vehicle StoppingAt(BuildableId id, params BuildableId[] stops) => new(id, VehicleType.Truck, id.Id, stops);

    private static FuelBurn BurnAt(IReadOnlyList<Vehicle> vehicles, params StationRecord[] records) => RefuellingAt(vehicles, records).Burn;

    private static TruckStationRefuelling RefuellingAt(IReadOnlyList<Vehicle> vehicles, params StationRecord[] records) =>
        Refuelling.OfTruckStations(
            [new TruckStation(Station, "", Dock, Unloads: false, Fluid: false, new PointInMetres(0, 0, 0)) { Records = records }],
            vehicles)[Station];

    private static TruckStationRefuelling RefuellingOf(ItemId? fuel, ItemId? otherFuel) => RefuellingAt(
        [StoppingAt(Truck, Dock, OtherDock) with { Fuel = fuel }, StoppingAt(OtherTruck, Dock, OtherDock) with { Fuel = otherFuel }],
        new StationRecord(Truck, 2, 60, EverRefuelled: true),
        new StationRecord(OtherTruck, 2, 60, EverRefuelled: true));

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_whose_vehicles_all_burn_one_fuel_burns_it_with_an_empty_slot_too()
    {
        TruckStationRefuelling refuelling = RefuellingOf(RocketFuel, RocketFuel);

        Assert.Equal((RocketFuel, RocketFuel), (refuelling.OnlyKnownFuel, refuelling.FuelWithAnEmptySlot));
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_whose_vehicles_burn_different_fuels_has_no_fuel_to_name()
    {
        TruckStationRefuelling refuelling = RefuellingOf(RocketFuel, ItemId.Of("Desc_Coal_C"));

        Assert.Equal(((ItemId?)null, (ItemId?)null), (refuelling.OnlyKnownFuel, refuelling.FuelWithAnEmptySlot));
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_vehicle_whose_fuel_is_not_known_leaves_an_empty_slots_fuel_open_and_the_other_vehicles_fuel_named()
    {
        TruckStationRefuelling refuelling = RefuellingOf(RocketFuel, otherFuel: null);

        Assert.Equal((RocketFuel, (ItemId?)null), (refuelling.OnlyKnownFuel, refuelling.FuelWithAnEmptySlot));
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_vehicle_that_only_docks_has_no_say_in_an_empty_slots_fuel()
    {
        TruckStationRefuelling refuelling = RefuellingAt(
            [StoppingAt(Truck, Dock, OtherDock) with { Fuel = RocketFuel }, StoppingAt(OtherTruck, Dock, OtherDock)],
            new StationRecord(Truck, 2, 60, EverRefuelled: true),
            new StationRecord(OtherTruck, 0, 60, EverRefuelled: false));

        Assert.Equal(RocketFuel, refuelling.FuelWithAnEmptySlot);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_burns_its_vehicles_fuel_per_dock_over_their_time_between_docks()
    {
        FuelBurn burn = BurnAt(
            [StoppingAt(Truck, Dock, OtherDock), StoppingAt(OtherTruck, Dock, OtherDock)],
            new StationRecord(Truck, 0.125m, 150, EverRefuelled: true),
            new StationRecord(OtherTruck, 2, 60, EverRefuelled: true));

        Assert.Equal(new FuelBurn.Known(Rate.Of(1, 20) + Rate.PerMinute(2)), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_vehicle_that_only_docks_at_a_truck_station_burns_nothing_there()
    {
        FuelBurn burn = BurnAt(
            [StoppingAt(Truck, Dock, OtherDock), StoppingAt(OtherTruck, Dock, OtherDock)],
            new StationRecord(Truck, 2, 60, EverRefuelled: true),
            new StationRecord(OtherTruck, 0, 60, EverRefuelled: false));

        Assert.Equal(new FuelBurn.Known(Rate.PerMinute(2)), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_record_of_a_vehicle_that_is_gone_or_driven_by_hand_is_ignored()
    {
        FuelBurn burn = BurnAt([StoppingAt(Truck, Dock, OtherDock)], new StationRecord(Truck, 2, 60, EverRefuelled: true), new StationRecord(OtherTruck, 5, 60, EverRefuelled: true));

        Assert.Equal(new FuelBurn.Known(Rate.PerMinute(2)), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_record_of_a_vehicle_without_the_station_among_its_stops_is_ignored()
    {
        FuelBurn burn = BurnAt(
            [StoppingAt(Truck, Dock, OtherDock), StoppingAt(OtherTruck, OtherDock)],
            new StationRecord(Truck, 2, 60, EverRefuelled: true),
            new StationRecord(OtherTruck, 5, 60, EverRefuelled: true));

        Assert.Equal(new FuelBurn.Known(Rate.PerMinute(2)), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_where_its_vehicles_only_dock_is_one_where_no_vehicle_refuels()
    {
        FuelBurn burn = BurnAt([StoppingAt(Truck, Dock, OtherDock)], new StationRecord(Truck, 0, 60, EverRefuelled: false));

        Assert.Equal(new FuelBurn.NoOneRefuels.NoVehicleRefuels(), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_no_vehicle_stops_at_is_one_where_no_vehicle_refuels()
    {
        Assert.Equal(new FuelBurn.NoOneRefuels.NoVehicleRefuels(), BurnAt([StoppingAt(Truck, OtherDock)]));
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_where_a_vehicle_stops_without_a_record_yet_burns_an_unknown_rate()
    {
        FuelBurn burn = BurnAt([StoppingAt(Truck, Dock, OtherDock), StoppingAt(OtherTruck, Dock, OtherDock)], new StationRecord(Truck, 2, 60, EverRefuelled: true));

        Assert.Equal(new FuelBurn.NotKnown(), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_record_of_one_dock_only_has_no_time_between_docks_and_leaves_the_rate_unknown()
    {
        FuelBurn burn = BurnAt([StoppingAt(Truck, Dock, OtherDock)], new StationRecord(Truck, 90, 0, EverRefuelled: true));

        Assert.Equal(new FuelBurn.NotKnown(), burn);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_vehicle_whose_fuel_per_dock_has_faded_to_nothing_still_refuels_there_at_no_rate()
    {
        FuelBurn burn = BurnAt([StoppingAt(Truck, Dock, OtherDock)], new StationRecord(Truck, 0, 60, EverRefuelled: true));

        Assert.Equal(new FuelBurn.Known(Rate.Zero), burn);
    }
}
