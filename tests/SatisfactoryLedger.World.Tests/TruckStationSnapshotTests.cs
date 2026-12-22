using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A28")]
public class TruckStationSnapshotTests
{
    private const string Fuel = "Desc_PackagedFuel_C";
    private static readonly BuildableId Station = BuildableId.Of("Persistent_Level:PersistentLevel.Build_TruckStation_C_1");
    private static readonly BuildableId Dock = BuildableId.Of("Persistent_Level:PersistentLevel.Build_VehiclePathNode_DockingStation_C_1");
    private static readonly BuildableId OtherDock = BuildableId.Of("Persistent_Level:PersistentLevel.Build_VehiclePathNode_DockingStation_C_2");
    private static readonly BuildableId Truck = BuildableId.Of("Persistent_Level:PersistentLevel.BP_Truck_C_1");

    private static SnapshotDocument World(IReadOnlyList<StationRecord> records, bool fuelInSlot = true, string? vehicleFuel = null)
    {
        var saved = new SavedWorld(
            new SaveInfo("Trucks", 517554, new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc)),
            [new SavedConsumer(Station, "Build_TruckStation_C") { Burns = fuelInSlot ? new HashSet<string> { Fuel } : new HashSet<string>() }],
            [],
            [])
        {
            VehiclePaths = new SavedVehiclePaths(
                [],
                [new TruckStation(Station, "Fuel stop", Dock, Unloads: false, Fluid: false, new PointInMetres(0, 0, 0)) { Records = records }],
                [new Vehicle(Truck, VehicleType.Truck, "Hauler", [Dock, OtherDock]) { Fuel = vehicleFuel is null ? null : ItemId.Of(vehicleFuel) }]),
        };
        return SnapshotDocument.FromJson(SnapshotDocument.Create(saved, TestWorldSnapshot.Catalog).ToJson());
    }

    private static Consumer StationOf(SnapshotDocument snapshot) => Assert.IsType<Consumer>(snapshot.ToWorldGraph().Find(Station));

    private static FuelBurn FuelBurnOf(SnapshotDocument snapshot) => StationOf(snapshot).FuelBurn;

    [Fact]
    public void A_truck_station_with_an_empty_slot_burns_the_fuel_its_vehicles_burn()
    {
        Consumer station = StationOf(World([new StationRecord(Truck, 3, 90, EverRefuelled: true)], fuelInSlot: false, vehicleFuel: "Desc_Coal_C"));

        Assert.Equal(new FuelBurn.Known(Rate.PerMinute(2)), station.FuelBurn);
        Assert.Equal([ItemId.Of("Desc_Coal_C")], station.Burns);
    }

    [Fact]
    public void Fuel_in_a_truck_stations_slot_goes_before_the_fuel_its_vehicles_burn()
    {
        Consumer station = StationOf(World([new StationRecord(Truck, 3, 90, EverRefuelled: true)], vehicleFuel: "Desc_Coal_C"));

        Assert.Equal([ItemId.Of(Fuel)], station.Burns);
    }

    [Theory]
    [InlineData(true, 90, null)]
    [InlineData(true, 0, "Desc_Coal_C")]
    [InlineData(false, 90, "Desc_Coal_C")]
    public void A_truck_station_with_an_empty_slot_burns_nothing_known_without_a_vehicle_that_refuels_a_rate_and_a_fuel(
        bool everRefuelled, int secondsBetweenDocks, string? vehicleFuel)
    {
        Consumer station = StationOf(World([new StationRecord(Truck, 3, secondsBetweenDocks, everRefuelled)], fuelInSlot: false, vehicleFuel));

        Assert.Equal(new FuelBurn.NotKnown(), station.FuelBurn);
        Assert.Empty(station.Burns);
    }

    [Fact]
    public void A_fuelled_truck_station_burns_what_its_records_say_its_vehicles_burn()
    {
        Assert.Equal(new FuelBurn.Known(Rate.PerMinute(2)), FuelBurnOf(World([new StationRecord(Truck, 3, 90, EverRefuelled: true)])));
    }

    [Fact]
    public void A_fuelled_truck_station_where_no_vehicle_refuels_takes_no_fuel()
    {
        Assert.Equal(new FuelBurn.NoOneRefuels.NoVehicleRefuels(), FuelBurnOf(World([new StationRecord(Truck, 0, 90, EverRefuelled: false)])));
    }

    [Fact]
    public void A_fuelled_truck_station_whose_vehicle_has_no_record_yet_keeps_what_is_left()
    {
        Assert.Equal(new FuelBurn.NotKnown(), FuelBurnOf(World([])));
    }

    [Fact]
    public void A_snapshot_from_before_the_records_were_read_keeps_what_is_left()
    {
        SnapshotDocument snapshot = World([new StationRecord(Truck, 0, 90, EverRefuelled: false)]);
        SnapshotDocument older = snapshot with
        {
            VehiclePaths = snapshot.VehiclePaths! with { Stations = [.. snapshot.VehiclePaths.Stations.Select(station => station with { Records = null })] },
        };

        Assert.Equal(new FuelBurn.NotKnown(), FuelBurnOf(older));
    }

    [Fact]
    public void A_snapshot_from_before_vehicle_paths_were_read_keeps_what_is_left()
    {
        SnapshotDocument snapshot = World([new StationRecord(Truck, 0, 90, EverRefuelled: false)]) with { VehiclePaths = null };

        Assert.Equal(new FuelBurn.NotKnown(), FuelBurnOf(snapshot));
    }

    [Fact]
    public void A_snapshot_keeps_each_truck_stations_records()
    {
        var record = Assert.Single(Assert.Single(World([new StationRecord(Truck, 0.125m, 166.2857m, EverRefuelled: true)]).VehiclePaths!.Stations).Records!);

        Assert.Equal((Truck.Id, 0.125m, 166.2857m, true), (record.Vehicle, record.FuelPerDock, record.SecondsBetweenDocks, record.EverRefuelled));
    }

    [Fact]
    public void The_f1_truck_station_of_the_Truck_Test_World_burns_the_figure_on_its_station_screen()
    {
        TruckStation f1 = Assert.Single(TruckTestWorld.Layout.Stations, station => station.Name == "f1 coal fuel limited");

        FuelBurn.Known burn = Assert.IsType<FuelBurn.Known>(Refuelling.OfTruckStations(TruckTestWorld.Layout.Stations, [.. TruckTestWorld.Layout.Vehicles])[f1.Id].Burn);

        Assert.Equal(0.0451, Math.Round(burn.PerMinute.ToDouble(), 4));
    }

    [Theory]
    [InlineData("b2 in")]
    [InlineData("B1 WRONG IN LOOP 1")]
    public void A_Truck_Test_World_station_where_a_vehicle_stops_without_a_record_yet_burns_an_unknown_rate(string name)
    {
        TruckStation station = Assert.Single(TruckTestWorld.Layout.Stations, station => station.Name == name);

        Assert.Equal(new FuelBurn.NotKnown(), Refuelling.OfTruckStations(TruckTestWorld.Layout.Stations, [.. TruckTestWorld.Layout.Vehicles])[station.Id].Burn);
    }

    [Theory]
    [InlineData("B3 1")]
    [InlineData("E4 WRONG IN")]
    public void A_Truck_Test_World_station_where_its_vehicles_only_dock_or_none_drives_by_itself_is_one_where_no_one_refuels(string name)
    {
        TruckStation station = Assert.Single(TruckTestWorld.Layout.Stations, station => station.Name == name);

        Assert.Equal(new FuelBurn.NoOneRefuels.NoVehicleRefuels(), Refuelling.OfTruckStations(TruckTestWorld.Layout.Stations, [.. TruckTestWorld.Layout.Vehicles])[station.Id].Burn);
    }
}
