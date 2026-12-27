using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

public class VehiclePathsOnTheMapTests
{
    private static readonly WorldMapResponse Map = WorldMap.For(Document, null);

    private static MapVehiclePath OnTheMap(string number) => Assert.Single(Map.VehiclePaths, path => path.Id == Path(number).Id);

    private static MapTruckStation StationOnTheMap(string name) => Assert.Single(Map.TruckStations, station => station.Name == name);

    [Fact]
    public void Every_vehicle_path_is_on_the_map_with_its_curve_in_metres()
    {
        MapVehiclePath path = OnTheMap("2147379832");

        Assert.Equal(189, Map.VehiclePaths.Count);
        Assert.Equal(64.0, Math.Round(Math.Sqrt(Math.Pow(path.Curve[^1].Location.X - path.Curve[0].Location.X, 2) + Math.Pow(path.Curve[^1].Location.Y - path.Curve[0].Location.Y, 2)), 1));
    }

    [Fact]
    public void A_vehicle_path_is_on_the_map_with_its_type_and_the_games_verdicts()
    {
        MapVehiclePath path = OnTheMap("2147379832");

        Assert.Equal(VehiclePathType.Universal, path.Type);
        Assert.Equal(
            [new PathVerdictResponse(VehicleType.Tractor, "Tractor", "Valid", 64.08), new PathVerdictResponse(VehicleType.Truck, "Truck", "Valid", 64.00), new PathVerdictResponse(VehicleType.Explorer, "Explorer", "Valid", 64.03)],
            path.Verdicts);
    }

    [Fact]
    public void Every_vehicle_path_on_the_map_has_its_condition()
    {
        Assert.Equal((VehiclePathCondition.Intersecting, VehiclePathCondition.Connected), (OnTheMap("2147103200").Condition, OnTheMap("2147379832").Condition));
        Assert.Equal(
            [(VehiclePathCondition.Connected, 149), (VehiclePathCondition.Intersecting, 37), (VehiclePathCondition.LooseEnd, 3)],
            Map.VehiclePaths.CountBy(path => path.Condition).OrderBy(count => count.Key).Select(count => (count.Key, count.Value)));
    }

    [Fact]
    public void The_paths_of_an_unused_vehicle_path_network_are_marked_unused_on_the_map()
    {
        MapVehiclePath unused = OnTheMap("2147095268");

        Assert.True(unused.Unused);
        Assert.All(Map.VehiclePaths.Where(path => path.VehiclePathNetwork != unused.VehiclePathNetwork), path => Assert.False(path.Unused));
    }

    [Fact]
    public void Vehicle_paths_joined_at_their_nodes_share_a_vehicle_path_network_on_the_map()
    {
        Assert.Equal(OnTheMap("2147372890").VehiclePathNetwork, OnTheMap("2147356363").VehiclePathNetwork);
        Assert.NotEqual(OnTheMap("2147372890").VehiclePathNetwork, OnTheMap("2147095268").VehiclePathNetwork);
    }

    [Fact]
    public void No_path_of_the_Truck_Test_World_is_legacy_on_the_map()
    {
        Assert.DoesNotContain(Map.VehiclePaths, path => path.Legacy);
    }

    [Fact]
    public void Every_truck_station_is_on_the_map_at_its_place_with_its_name()
    {
        MapTruckStation station = StationOnTheMap("Not connected station");

        Assert.Equal(51, Map.TruckStations.Count);
        Assert.Equal("Persistent_Level:PersistentLevel.Build_TruckStation_C_2147131629", station.Id);
        Assert.NotEqual(0, station.Place.X);
    }

    [Theory]
    [InlineData("IO IN", false, false)]
    [InlineData("IO OUT", true, false)]
    public void A_truck_station_is_on_the_map_loading_or_unloading_solid_or_fluid(string name, bool unloads, bool fluid)
    {
        MapTruckStation station = StationOnTheMap(name);

        Assert.Equal((unloads, fluid), (station.Unloads, station.Fluid));
    }

    [Fact]
    public void A_fluid_truck_station_is_fluid_on_the_map()
    {
        Assert.Equal(2, Map.TruckStations.Count(station => station.Fluid));
    }

    [Fact]
    public void A_truck_station_shares_the_vehicle_path_network_of_the_paths_at_its_docking_node()
    {
        Assert.Equal((OnTheMap("2147372890").VehiclePathNetwork, false), (StationOnTheMap("IO IN").VehiclePathNetwork, StationOnTheMap("IO IN").Unused));
    }

    [Fact]
    public void A_truck_station_off_the_paths_is_on_an_unused_vehicle_path_network_of_its_own()
    {
        MapTruckStation station = StationOnTheMap("E1 BUILT BEFORE");

        Assert.True(station.Unused);
        Assert.DoesNotContain(Map.VehiclePaths, path => path.VehiclePathNetwork == station.VehiclePathNetwork);
        Assert.Single(Map.TruckStations, other => other.VehiclePathNetwork == station.VehiclePathNetwork);
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_where_a_vehicle_refuels_is_on_the_map_with_the_fuel_it_hands_out_a_minute()
    {
        MapTruckStation f1 = StationOnTheMap("f1 coal fuel limited");

        Assert.Equal((StationRefuelling.Known, 0.0451, "Desc_Coal_C"), (f1.Refuelling, f1.FuelPerMinute, f1.Fuel));
    }

    [Theory]
    [Trait("Rule", "BR-A28")]
    [InlineData("b2 in", StationRefuelling.NotKnown)]
    [InlineData("B3 1", StationRefuelling.NoVehicleRefuels)]
    public void A_truck_station_whose_burn_is_not_a_rate_is_on_the_map_without_one(string name, StationRefuelling refuelling)
    {
        MapTruckStation station = StationOnTheMap(name);

        Assert.Equal((refuelling, (double?)null, (string?)null), (station.Refuelling, station.FuelPerMinute, station.Fuel));
    }

    [Fact]
    public void A_truck_station_no_vehicle_has_docked_at_yet_is_on_the_map_with_the_fuel_in_its_slot()
    {
        MapTruckStation station = StationOnTheMap("B1 WRONG IN LOOP 1");

        Assert.Equal(StationRefuelling.NotKnown, station.Refuelling);
        Assert.Equal(["Desc_PackagedIonizedFuel_C"], station.FuelInSlot!);
    }

    [Fact]
    public void A_truck_station_is_on_the_map_with_the_cargo_it_holds()
    {
        const string cargo = "Desc_IronPlate_C";
        string id = StationOnTheMap("IO IN").Id;
        SnapshotDocument holding = Document with
        {
            Buildables = [.. Document.Buildables.Select(buildable => buildable.Id == id ? buildable with { Stock = new Dictionary<string, decimal> { [cargo] = 200 } } : buildable)],
        };

        MapTruckStation station = Assert.Single(WorldMap.For(holding, null).TruckStations, station => station.Id == id);

        Assert.Equal(200, station.Holds![cargo]);
    }

    [Fact]
    public void A_truck_station_that_loads_is_on_the_map_with_the_cargo_its_belts_bring()
    {
        Assert.Equal(["Desc_OreIron_C"], StationOnTheMap("IO IN").Cargo);
    }

    [Fact]
    public void A_truck_station_that_unloads_is_on_the_map_with_the_cargo_its_vehicles_loaded_elsewhere()
    {
        Assert.Equal(["Desc_OreIron_C"], StationOnTheMap("IO OUT").Cargo);
    }

    [Fact]
    public void The_fuel_a_belt_brings_for_a_truck_stations_slot_is_not_its_cargo()
    {
        Assert.Empty(StationOnTheMap("B1 WRONG IN LOOP 1").Cargo);
    }

    [Fact]
    public void A_truck_station_without_a_belt_or_pipe_is_on_the_map_without_its_cargo_and_fuel_slot()
    {
        MapTruckStation station = StationOnTheMap("E1 BUILT BEFORE");

        Assert.Null(station.Holds);
        Assert.Null(station.FuelInSlot);
    }

    [Fact]
    public void Every_truck_station_is_on_the_map_as_a_building_also_without_a_belt_or_pipe()
    {
        WorldMapResponse map = WorldMap.For(Document, null);
        List<string> buildings = [.. map.Providers.Select(provider => provider.Id), .. map.Consumers.Select(consumer => consumer.Id)];

        Assert.All(map.TruckStations, station => Assert.Single(buildings, id => id == station.Id));
    }

    [Fact]
    public void A_truck_station_without_a_belt_or_pipe_stands_on_the_map_as_the_save_has_it()
    {
        WorldMapResponse map = WorldMap.For(Document, null);
        TruckStationDocument loads = Document.VehiclePaths!.Stations.Single(station => station.Name == "E1 Wrong IN");
        TruckStationDocument unloads = Document.VehiclePaths.Stations.Single(station => station.Name == "E2 Wrong Out");

        MapBuilding loading = Assert.Single(map.Consumers, building => building.Id == loads.Id);
        MapProvider unloading = Assert.Single(map.Providers, building => building.Id == unloads.Id);
        Assert.Equal(("Build_TruckStation_C", loads.Place.X, loads.Place.Y, loads.Place.Z, loads.Yaw), (loading.ClassName, loading.Position.X, loading.Position.Y, loading.Position.Z, loading.Yaw));
        Assert.Equal(("Build_TruckStation_C", unloads.Place.X, unloads.Place.Y, unloads.Place.Z, unloads.Yaw), (unloading.ClassName, unloading.Position.X, unloading.Position.Y, unloading.Position.Z, unloading.Yaw));
    }

    [Fact]
    public void A_truck_station_read_before_its_class_was_is_on_the_map_without_a_building_when_nothing_is_connected()
    {
        VehiclePathLayoutDocument layout = Document.VehiclePaths!;
        string id = layout.Stations.Single(station => station.Name == "E1 Wrong IN").Id;
        WorldMapResponse map = WorldMap.For(
            Document with { VehiclePaths = layout with { Stations = [.. layout.Stations.Select(station => station with { ClassName = null, Yaw = null })] } }, null);

        Assert.DoesNotContain(map.Consumers, building => building.Id == id);
        Assert.Contains(map.TruckStations, station => station.Id == id);
    }

    [Fact]
    public void A_truck_station_is_on_the_map_with_the_vehicles_that_stop_there()
    {
        Assert.Equal([new StoppingVehicle("B3 Through", VehicleType.Truck, "Truck"), new StoppingVehicle("b3 sll", VehicleType.Truck, "Truck")], StationOnTheMap("B3 1").Vehicles);
    }

    [Fact]
    public void Every_vehicle_that_drives_by_itself_is_on_the_map()
    {
        Assert.Equal((28, true), (Map.Vehicles.Count, Map.HoldsSavedPlaces));
    }

    [Fact]
    public void A_vehicle_is_on_the_map_at_its_saved_place_in_metres_with_the_way_it_faced()
    {
        MapVehicle vehicle = Assert.Single(Map.Vehicles, vehicle => vehicle.Id == Vehicle("v1").Id.Id);

        Assert.Equal(
            (VehicleType.FluidTruck, 2271.62, -1592.52, 90),
            (vehicle.Type, vehicle.Place.X, vehicle.Place.Y, Math.Round(vehicle.Yaw)));
    }

    [Fact]
    public void A_snapshot_from_before_saved_places_were_read_has_its_paths_on_the_map_and_no_vehicles()
    {
        VehiclePathLayoutDocument layout = Document.VehiclePaths!;
        WorldMapResponse map = WorldMap.For(
            Document with
            {
                VehiclePaths = layout with { HoldsSavedPlaces = null, Vehicles = [.. layout.Vehicles.Select(vehicle => vehicle with { SavedPlace = null })] },
            },
            null);

        Assert.Equal((189, 0, false), (map.VehiclePaths.Count, map.Vehicles.Count, map.HoldsSavedPlaces));
    }

    [Fact]
    public void A_snapshot_from_before_vehicle_paths_were_read_has_none_on_the_map()
    {
        WorldMapResponse map = WorldMap.For(Document with { VehiclePaths = null }, null);

        Assert.Equal((0, 0), (map.VehiclePaths.Count, map.TruckStations.Count));
    }

    [Fact]
    public void A_snapshot_of_a_world_without_vehicle_paths_has_none_on_the_map()
    {
        Assert.Empty(WorldMap.For(TestWorldSnapshot.Document, null).VehiclePaths);
    }

    [Fact]
    public void A_stored_version_17_snapshot_reads_as_one_from_before_vehicle_paths_were_read()
    {
        SnapshotDocument read = SnapshotDocument.FromJson(File.ReadAllText("Fixtures/RailTestWorldSnapshotV17.json"));

        Assert.Null(read.VehiclePaths);
    }
}
