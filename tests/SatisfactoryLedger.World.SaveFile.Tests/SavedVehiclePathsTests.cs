using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using SatisfactorySaveNet;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;

using CurvePoint = SatisfactoryLedger.World.Domain.Rails.CurvePoint;
using PointInMetres = SatisfactoryLedger.World.Domain.Rails.PointInMetres;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;
using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedVehiclePathsTests
{
    private static SavedVehiclePaths Saved => TruckTestWorldSave.VehiclePaths;

    private static VehiclePath PathNamed(string name) => Assert.Single(Saved.Paths, path => path.Id == Id(name));

    private static TruckStation StationNamed(string name) => Assert.Single(Saved.Stations, station => station.Name == name);

    private static Vehicle VehicleNamed(string name) => Assert.Single(Saved.Vehicles, vehicle => vehicle.Name == name);

    private static IEnumerable<PointInMetres> PointsAlong(IReadOnlyList<CurvePoint> curve) =>
        curve.Zip(curve.Skip(1)).SelectMany(piece => Enumerable.Range(0, 201).Select(step => PointOn(piece.First, piece.Second, step / 200.0)));

    private static PointInMetres PointOn(CurvePoint from, CurvePoint to, double t)
    {
        double Along(Func<PointInMetres, double> axis) =>
            (((2 * t * t * t) - (3 * t * t) + 1) * axis(from.Location))
            + (((t * t * t) - (2 * t * t) + t) * axis(from.LeaveTangent))
            + (((-2 * t * t * t) + (3 * t * t)) * axis(to.Location))
            + (((t * t * t) - (t * t)) * axis(to.ArriveTangent));
        return new PointInMetres(Along(point => point.X), Along(point => point.Y), Along(point => point.Z));
    }

    [Fact]
    public void The_Truck_Test_World_holds_its_vehicle_paths_over_the_five_types()
    {
        Dictionary<VehiclePathType, int> perType = Saved.Paths.GroupBy(path => path.Type).ToDictionary(group => group.Key, group => group.Count());

        Assert.Equal(
            new Dictionary<VehiclePathType, int>
            {
                [VehiclePathType.Universal] = 167,
                [VehiclePathType.Truck] = 6,
                [VehiclePathType.Tractor] = 6,
                [VehiclePathType.Explorer] = 6,
                [VehiclePathType.FactoryCart] = 4,
            },
            perType);
    }

    [Fact]
    public void A_vehicle_path_runs_from_its_start_node_to_its_end_node()
    {
        VehiclePath path = PathNamed("Build_VehiclePath_Universal_C_2147379832");

        Assert.Equal((Id("Build_VehiclePathNode_Default_C_2147380152"), Id("Build_VehiclePathNode_Default_C_2147379831")), (path.Start, path.End));
    }

    [Fact]
    public void A_vehicle_path_carries_the_games_verdict_and_virtual_length_per_vehicle_type()
    {
        VehiclePath path = PathNamed("Build_VehiclePath_Universal_C_2147379832");

        Assert.Equal(
            [("Tractor", "Valid", 64.08), ("Truck", "Valid", 64.00), ("Explorer", "Valid", 64.03)],
            path.Verdicts.Select(verdict => (verdict.For.ToString(), verdict.Verdict, Math.Round(verdict.VirtualLengthMetres, 2))));
    }

    [Fact]
    public void A_factory_cart_path_is_judged_for_the_factory_cart_only()
    {
        Assert.All(
            Saved.Paths.Where(path => path.Type == VehiclePathType.FactoryCart),
            path => Assert.Equal([VehicleType.FactoryCart], path.Verdicts.Select(verdict => verdict.For)));
    }

    [Fact]
    public void A_vehicle_paths_curve_is_in_metres_in_the_world()
    {
        VehiclePath path = PathNamed("Build_VehiclePath_Universal_C_2147379832");

        Assert.Equal(64.0, Math.Round(path.Curve[0].Location.DistanceTo(path.Curve[^1].Location), 2));
    }

    [Fact]
    public void A_vehicle_path_knows_which_of_its_blocks_overlap_another_paths()
    {
        VehiclePath path = PathNamed("Build_VehiclePath_Universal_C_2147103200");

        Assert.Equal([new BlockOverlap(0, new PathBlock(Id("Build_VehiclePath_Universal_C_2147098217"), 0))], path.Overlaps);
    }

    [Fact]
    public void A_vehicle_path_knows_how_many_blocks_it_has()
    {
        Assert.All(Saved.Paths, path => Assert.True(path.BlockCount > path.Overlaps.Select(overlap => overlap.Block).DefaultIfEmpty(-1).Max()));
        Assert.Contains(Saved.Paths, path => path.BlockCount > 1);
    }

    [Fact]
    public void No_path_of_the_Truck_Test_World_is_legacy()
    {
        Assert.DoesNotContain(Saved.Paths, path => path.Legacy);
    }

    [Fact]
    public void A_path_the_game_made_from_a_route_recorded_before_1_2_is_legacy()
    {
        VehiclePath path = Assert.Single(VehiclePathsFromSave.Of(SavedObjects([VehiclePathActor("Build_VehiclePath_Universal_C_1", legacy: true)])).Paths);

        Assert.True(path.Legacy);
    }

    [Fact]
    public void The_vehicles_that_drive_by_themselves_are_read_and_those_driven_by_hand_left_out()
    {
        Dictionary<VehicleType, int> perType = Saved.Vehicles.GroupBy(vehicle => vehicle.Type).ToDictionary(group => group.Key, group => group.Count());

        Assert.Equal(
            new Dictionary<VehicleType, int>
            {
                [VehicleType.Truck] = 22,
                [VehicleType.FluidTruck] = 2,
                [VehicleType.Tractor] = 1,
                [VehicleType.Explorer] = 2,
                [VehicleType.FactoryCart] = 1,
            },
            perType);
        Assert.DoesNotContain(Saved.Vehicles, vehicle => vehicle.Name is "E2 WRONG TRUCK" or "E4 WRONG");
    }

    [Fact]
    public void A_vehicles_stops_are_the_path_nodes_it_docks_at()
    {
        Vehicle r1 = Assert.Single(Saved.Vehicles, vehicle => vehicle.Name == "R1");

        Assert.Equal(2, r1.Stops.Count);
        Assert.All(r1.Stops, stop => Assert.Contains(Saved.Paths, path => path.End == stop));
    }

    [Fact]
    public void A_vehicle_keeps_a_stop_whose_path_node_is_gone()
    {
        const string GoneNode = "00000000-0000-0000-0000-00000000dead";
        ActorObject node = new()
        {
            TypePath = "/Game/FactoryGame/Buildable/Factory/VehiclePath/Build_VehiclePathNode_Universal.Build_VehiclePathNode_Universal_C",
            ObjectReference = Reference(LevelPath + "Build_VehiclePathNode_Universal_C_1"),
            Properties = [new StructProperty { Name = "mPathNodeGUID", Value = new SatisfactorySaveNet.Abstracts.Model.Typed.Guid { Value = "00000000-0000-0000-0000-000000000001" } }],
        };
        ActorObject truck = new()
        {
            TypePath = "/Game/FactoryGame/Buildable/Vehicle/Truck/BP_Truck.BP_Truck_C",
            ObjectReference = Reference(LevelPath + "BP_Truck_C_1"),
        };
        ComponentObject identifier = new()
        {
            TypePath = "/Script/FactoryGame.FGWheeledVehicleIdentifier",
            ObjectReference = Reference(LevelPath + "FGWheeledVehicleIdentifier_1"),
            Properties =
            [
                new ObjectProperty { Name = "mOwnerVehicle", Value = Reference(LevelPath + "BP_Truck_C_1") },
                new BoolProperty { Name = "mIsAutopilotEnabled", Value = 1 },
                new ArrayProperty
                {
                    Name = "mVehicleRoute",
                    Property = new ArrayStructProperty
                    {
                        Values =
                        [
                            new SatisfactorySaveNet.Abstracts.Model.Typed.Guid { Value = "00000000-0000-0000-0000-000000000001" },
                            new SatisfactorySaveNet.Abstracts.Model.Typed.Guid { Value = GoneNode },
                        ],
                    },
                },
            ],
        };

        Vehicle vehicle = Assert.Single(VehiclePathsFromSave.Of(SavedObjects([node, truck, identifier])).Vehicles);

        Assert.Equal([Id("Build_VehiclePathNode_Universal_C_1"), BuildableId.Of(GoneNode)], vehicle.Stops);
    }

    [Fact]
    public void Every_vehicle_that_drives_by_itself_has_a_saved_place_on_a_vehicle_path()
    {
        List<PointInMetres> alongThePaths = [.. Saved.Paths.SelectMany(path => PointsAlong(path.Curve))];

        Assert.Equal(28, Saved.Vehicles.Count(vehicle => vehicle.SavedPlace is not null));
        Assert.All(Saved.Vehicles, vehicle => Assert.InRange(alongThePaths.Min(vehicle.SavedPlace!.Place.DistanceTo), 0, 0.5));
    }

    [Fact]
    public void A_vehicles_saved_place_is_in_metres_in_the_world()
    {
        PointInMetres place = VehicleNamed("E1").SavedPlace!.Place;

        Assert.Equal((2340.62, -1493.48, 76.38), (Math.Round(place.X, 2), Math.Round(place.Y, 2), Math.Round(place.Z, 2)));
    }

    [Theory]
    [InlineData("E1", 1, 0)]
    [InlineData("v1", 0, 1)]
    [InlineData("E2 WRONG TRACTOR", -1, 0)]
    public void A_vehicle_on_a_straight_path_faced_the_way_the_path_runs(string name, double east, double south)
    {
        double yaw = VehicleNamed(name).SavedPlace!.Yaw * Math.PI / 180;

        Assert.Equal((east, south), (Math.Round(Math.Cos(yaw), 2) + 0.0, Math.Round(Math.Sin(yaw), 2) + 0.0));
    }

    [Fact]
    public void A_vehicle_is_read_with_its_saved_vehicle_error()
    {
        Assert.Equal(
            ["Deadlocked", "Deadlocked", "StationUnreachable", "StationUnreachable", "TooFewStations"],
            Saved.Vehicles.Select(vehicle => vehicle.Error).OfType<string>().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_vehicle_is_read_with_the_fuel_in_its_tank()
    {
        Assert.Equal(
            ("Desc_Coal_C", "Desc_PackagedIonizedFuel_C"),
            (Assert.Single(Saved.Vehicles, vehicle => vehicle.Name == "f1").Fuel?.Id, Assert.Single(Saved.Vehicles, vehicle => vehicle.Name == "R1").Fuel?.Id));
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_is_read_with_its_record_of_each_vehicle_that_docks_there()
    {
        Vehicle f1 = Assert.Single(Saved.Vehicles, vehicle => vehicle.Name == "f1");

        StationRecord record = Assert.Single(StationNamed("f1 coal fuel limited").Records);

        Assert.Equal((f1.Id, 0.125m, 166.2857m, true), (record.Vehicle, record.FuelPerDock, Math.Round(record.SecondsBetweenDocks, 4), record.EverRefuelled));
    }

    [Fact]
    [Trait("Rule", "BR-A28")]
    public void A_truck_station_keeps_the_records_of_vehicles_driven_by_hand()
    {
        Assert.Equal(3, StationNamed("b2 in").Records.Count);
        Assert.Equal(2, StationNamed("B3 1").Records.Count);
        Assert.Empty(StationNamed("E4 WRONG IN").Records);
    }

    [Fact]
    public void Every_truck_station_of_the_Truck_Test_World_is_read_with_its_docking_node()
    {
        Assert.Equal(51, Saved.Stations.Count);
        Assert.All(Saved.Stations, station => Assert.Contains("Build_VehiclePathNode_DockingStation_C_", station.DockingNode.Id, StringComparison.Ordinal));
    }

    [Fact]
    public void A_truck_station_is_read_with_its_name_docking_node_and_place()
    {
        TruckStation station = StationNamed("Not connected station");

        Assert.Equal(Id("Build_TruckStation_C_2147131629"), station.Id);
        Assert.Equal(Id("Build_VehiclePathNode_DockingStation_C_2147131628"), station.DockingNode);
        Assert.NotEqual(0, station.Place.X);
    }

    [Theory]
    [InlineData("IO IN", false)]
    [InlineData("IO OUT", true)]
    public void A_truck_station_loads_unless_the_save_sets_it_to_unload(string name, bool unloads)
    {
        Assert.Equal(unloads, StationNamed(name).Unloads);
    }

    [Fact]
    public void A_fluid_truck_station_is_fluid_and_a_truck_station_solid()
    {
        Assert.Equal(2, Saved.Stations.Count(station => station.Fluid));
        Assert.False(StationNamed("IO IN").Fluid);
    }

    [Theory]
    [InlineData("IO IN", "Build_ConveyorBeltMk6_C_2147365752")]
    [InlineData("r1 IN", "Build_ConveyorLiftMk6_C_2147417912")]
    public void A_truck_station_is_read_with_the_fuel_in_its_slot_and_the_belt_on_its_fuel_input(string name, string belt)
    {
        StationFuel fuel = StationNamed(name).Fuel!;

        Assert.Equal([ItemId.Of("Desc_PackagedIonizedFuel_C")], fuel.InSlot);
        Assert.Equal(Id(belt), fuel.Belt);
    }

    [Fact]
    public void A_fluid_truck_station_takes_its_fuel_from_an_input_of_its_own()
    {
        TruckStation station = Assert.Single(Saved.Stations, station => station.Id == Id("Build_FluidTruckStation_C_2147179821"));

        Assert.Equal(Id("Build_ConveyorBeltMk6_C_2147175513"), station.Fuel!.Belt);
    }

    [Fact]
    public void A_belt_that_brings_only_cargo_is_no_fuel_belt()
    {
        TruckStation station = Assert.Single(Saved.Stations, station => station.Id == Id("Build_TruckStation_C_2146988390"));

        Assert.Empty(station.Fuel!.InSlot);
        Assert.Null(station.Fuel.Belt);
    }

    [Fact]
    public void The_fuel_slot_of_a_truck_station_without_a_belt_or_pipe_is_read()
    {
        ActorObject station = new()
        {
            TypePath = "/Game/FactoryGame/Buildable/Factory/TruckStation/Build_TruckStation.Build_TruckStation_C",
            ObjectReference = Reference(LevelPath + "Build_TruckStation_C_1"),
            Properties = [new ObjectProperty { Name = "mDockingPathNode", Value = Reference(LevelPath + "Build_VehiclePathNode_DockingStation_C_1") }],
        };

        TruckStation read = Assert.Single(VehiclePathsFromSave.Of(SavedObjects(
            [station, Inventory(LevelPath + "Build_TruckStation_C_1.FuelInventory", "Desc_Coal_C", 40)])).Stations);

        Assert.Equal([ItemId.Of("Desc_Coal_C")], read.Fuel!.InSlot);
        Assert.Null(read.Fuel.Belt);
    }

    [Fact]
    public void A_truck_station_never_renamed_has_no_name_rather_than_the_games_string_table_key()
    {
        ComponentObject identifier = new()
        {
            TypePath = "/Script/FactoryGame.FGDockingStationIdentifier",
            ObjectReference = Reference(LevelPath + "FGDockingStationIdentifier_1"),
            Properties =
            [
                new ObjectProperty { Name = "mStation", Value = Reference(LevelPath + "Build_TruckStation_C_1") },
                new TextProperty { Name = "mStationName", HistoryType = 11, TableId = "/Game/FactoryGame/Interface/UI/StringTables/Buildables", TextKey = "Transport/RoadVehicles/Infrastructure/TruckStation" },
            ],
        };
        ActorObject station = new()
        {
            TypePath = "/Game/FactoryGame/Buildable/Factory/TruckStation/Build_TruckStation.Build_TruckStation_C",
            ObjectReference = Reference(LevelPath + "Build_TruckStation_C_1"),
            Properties = [new ObjectProperty { Name = "mDockingPathNode", Value = Reference(LevelPath + "Build_VehiclePathNode_DockingStation_C_1") }],
        };

        TruckStation read = Assert.Single(VehiclePathsFromSave.Of(SavedObjects([identifier, station])).Stations);

        Assert.Equal("", read.Name);
    }

    [Fact]
    public void The_Truck_Test_World_holds_fourteen_truck_stations_never_renamed()
    {
        Assert.Equal(14, Saved.Stations.Count(station => station.Name == ""));
    }

    [Fact]
    public void The_fork_knows_the_fluid_truck_as_a_vehicle()
    {
        Assert.True(KnownConstants.IsVehicle("/Game/FactoryGame/Buildable/Vehicle/Truck/BP_FluidTruck.BP_FluidTruck_C"));
    }

    [Fact]
    public void The_older_test_worlds_hold_no_vehicle_paths()
    {
        Assert.Equal((0, 0), (Save.VehiclePaths.Paths.Count, PipeTestWorldSave.VehiclePaths.Paths.Count));
    }

    private static ActorObject VehiclePathActor(string name, bool legacy) => new()
    {
        TypePath = "/Game/FactoryGame/Buildable/Vehicle/VehiclePath/Build_VehiclePath_Universal.Build_VehiclePath_Universal_C",
        ObjectReference = Reference(LevelPath + name),
        Properties =
        [
            new ObjectProperty { Name = "mStartNode", Value = Reference(LevelPath + "Build_VehiclePathNode_Default_C_1") },
            new ObjectProperty { Name = "mEndNode", Value = Reference(LevelPath + "Build_VehiclePathNode_Default_C_2") },
            new BoolProperty { Name = "mIsLegacyPath", Value = (sbyte)(legacy ? 1 : 0) },
        ],
    };
}
