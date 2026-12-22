using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A28")]
public class TruckStationFindingsTests
{
    private const string Fuel = "Desc_PackagedFuel_C";
    private const string ScoutFuel = "Desc_Coal_C";
    private static readonly string Fed = TestWorldSnapshot.Id("Build_TruckStation_C_1");
    private static readonly string Lonely = TestWorldSnapshot.Id("Build_TruckStation_C_2");
    private static readonly string Idle = TestWorldSnapshot.Id("Build_TruckStation_C_3");
    private static readonly string Unknown = TestWorldSnapshot.Id("Build_TruckStation_C_4");
    private static readonly string Faded = TestWorldSnapshot.Id("Build_TruckStation_C_5");
    private static readonly string Empty = TestWorldSnapshot.Id("Build_TruckStation_C_6");
    private static readonly string EmptyAndIdle = TestWorldSnapshot.Id("Build_TruckStation_C_7");
    private static readonly string Container = TestWorldSnapshot.Id("Build_StorageContainerMk1_C_1");
    private static readonly string Belt = TestWorldSnapshot.Id("Build_ConveyorBeltMk1_C_1");
    private static readonly BuildableId Truck = BuildableId.Of(TestWorldSnapshot.Id("BP_Truck_C_1"));
    private static readonly BuildableId Tractor = BuildableId.Of(TestWorldSnapshot.Id("BP_Tractor_C_1"));

    private static readonly BuildableId Explorer = BuildableId.Of(TestWorldSnapshot.Id("BP_Explorer_C_1"));

    private static readonly AnalysisResponse Analysis = Analyse();

    private static BuildableId Dock(string station) => BuildableId.Of(station + "_dock");

    private static TruckStation Station(string id, params StationRecord[] records) =>
        new(BuildableId.Of(id), "", Dock(id), Unloads: false, Fluid: false, new PointInMetres(0, 0, 0)) { Records = records };

    private static AnalysisResponse Analyse()
    {
        static HashSet<string> Fuelled() => [Fuel];
        var saved = new SavedWorld(
            new SaveInfo("Trucks", 517554, new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc)),
            [
                new SavedLogistics(BuildableId.Of(Container), "Build_StorageContainerMk1_C", LogisticsKind.StorageContainer)
                {
                    Stock = new Dictionary<string, decimal> { [Fuel] = 500 },
                },
                new SavedLogistics(BuildableId.Of(Belt), "Build_ConveyorBeltMk1_C", LogisticsKind.Belt),
                new SavedConsumer(BuildableId.Of(Fed), "Build_TruckStation_C") { Burns = Fuelled() },
                new SavedConsumer(BuildableId.Of(Lonely), "Build_TruckStation_C") { Burns = Fuelled() },
                new SavedConsumer(BuildableId.Of(Idle), "Build_TruckStation_C") { Burns = Fuelled() },
                new SavedConsumer(BuildableId.Of(Unknown), "Build_TruckStation_C") { Burns = Fuelled() },
                new SavedConsumer(BuildableId.Of(Faded), "Build_TruckStation_C") { Burns = Fuelled() },
                new SavedConsumer(BuildableId.Of(Empty), "Build_TruckStation_C") { Burns = new HashSet<string>() },
                new SavedConsumer(BuildableId.Of(EmptyAndIdle), "Build_TruckStation_C") { Burns = new HashSet<string>() },
            ],
            [new Connection(BuildableId.Of(Container), BuildableId.Of(Belt)), new Connection(BuildableId.Of(Belt), BuildableId.Of(Fed))],
            [])
        {
            VehiclePaths = new SavedVehiclePaths(
                [],
                [
                    Station(Fed, new StationRecord(Truck, 3, 90, EverRefuelled: true)),
                    Station(Lonely, new StationRecord(Tractor, 1, 60, EverRefuelled: true)),
                    Station(Idle, new StationRecord(Truck, 0, 90, EverRefuelled: false)),
                    Station(Unknown),
                    Station(Faded, new StationRecord(Tractor, 0, 60, EverRefuelled: true)),
                    Station(Empty, new StationRecord(Explorer, 3, 60, EverRefuelled: true)),
                    Station(EmptyAndIdle, new StationRecord(Explorer, 0, 60, EverRefuelled: false)),
                ],
                [
                    new Vehicle(Truck, VehicleType.Truck, "Hauler", [Dock(Fed), Dock(Idle), Dock(Unknown)]),
                    new Vehicle(Tractor, VehicleType.Tractor, "Puller", [Dock(Lonely), Dock(Faded)]),
                    new Vehicle(Explorer, VehicleType.Explorer, "Scout", [Dock(Empty), Dock(EmptyAndIdle)]) { Fuel = ItemId.Of(ScoutFuel) },
                ]),
        };
        SnapshotDocument snapshot = SnapshotDocument.FromJson(SnapshotDocument.Create(saved, TestWorldSnapshot.Catalog).ToJson());
        return SnapshotAnalysis.For(snapshot, new TestAnalysis().Into(Belt, Fuel, 2).Build());
    }

    [Fact]
    public void Every_truck_station_where_vehicles_refuel_or_none_does_is_a_finding_with_its_fuel()
    {
        Assert.Equal(
            new Dictionary<string, string> { [Fed] = Fuel, [Lonely] = Fuel, [Idle] = Fuel, [Faded] = Fuel, [Empty] = ScoutFuel },
            Analysis.TruckStations.ToDictionary(station => station.Id, station => station.Fuel));
    }

    [Fact]
    public void A_truck_station_fed_by_a_belt_gets_all_the_fuel_its_vehicles_burn()
    {
        TruckStationFinding fed = Assert.Single(Analysis.TruckStations, station => station.Id == Fed);

        Assert.Equal((2.0, 2.0, "Build_TruckStation_C"), (fed.Burns, fed.Supplied, fed.ClassName));
    }

    [Fact]
    public void A_truck_station_where_no_vehicle_refuels_says_so_and_burns_nothing()
    {
        TruckStationFinding idle = Assert.Single(Analysis.TruckStations, station => station.Id == Idle);

        Assert.Equal((true, (double?)null, 0.0), (idle.NoVehicleRefuels, idle.Burns, idle.Supplied));
    }

    [Fact]
    public void A_truck_station_that_ran_dry_is_short_of_the_fuel_its_vehicles_burn()
    {
        TruckStationFinding empty = Assert.Single(Analysis.TruckStations, station => station.Id == Empty);

        Assert.Equal((ScoutFuel, 3.0, 0.0, false), (empty.Fuel, empty.Burns, empty.Supplied, empty.NoVehicleRefuels));
    }

    [Fact]
    public void Truck_stations_are_listed_least_supplied_first_then_those_that_burn_nothing_now_and_those_where_no_vehicle_refuels_last()
    {
        Assert.Equal([Lonely, Empty, Fed, Faded, Idle], Analysis.TruckStations.Select(station => station.Id));
    }

    [Fact]
    public void A_truck_station_is_never_a_drone_port_finding()
    {
        Assert.Empty(Analysis.DronePorts);
    }
}
