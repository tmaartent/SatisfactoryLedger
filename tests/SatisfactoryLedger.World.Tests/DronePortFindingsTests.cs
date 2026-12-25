using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A16")]
public class DronePortFindingsTests
{
    private const string RocketFuel = "Desc_PackagedRocketFuel_C";
    private static readonly string Hub = TestWorldSnapshot.Id("Build_DroneStation_C_1");
    private static readonly string Home = TestWorldSnapshot.Id("Build_DroneStation_C_2");
    private static readonly string Lonely = TestWorldSnapshot.Id("Build_DroneStation_C_3");
    private static readonly string Idle = TestWorldSnapshot.Id("Build_DroneStation_C_4");
    private static readonly string Container = TestWorldSnapshot.Id("Build_StorageContainerMk1_C_1");
    private static readonly string Belt = TestWorldSnapshot.Id("Build_ConveyorBeltMk1_C_1");

    private static readonly AnalysisResponse Analysis = Analyse();

    private static AnalysisResponse Analyse()
    {
        static HashSet<string> Fuel() => [RocketFuel];
        var saved = new SavedWorld(
            new SaveInfo("Drones", 517554, new DateTime(2026, 11, 7, 0, 0, 0, DateTimeKind.Utc)),
            [
                new SavedLogistics(BuildableId.Of(Container), "Build_StorageContainerMk1_C", LogisticsKind.StorageContainer)
                {
                    Stock = new Dictionary<string, decimal> { [RocketFuel] = 500 },
                },
                new SavedLogistics(BuildableId.Of(Belt), "Build_ConveyorBeltMk1_C", LogisticsKind.Belt),
                new SavedProvider(BuildableId.Of(Hub), "Build_DroneStation_C", Node: null, ClockSpeed.Percent(100)) { Burns = Fuel() },
                new SavedConsumer(BuildableId.Of(Home), "Build_DroneStation_C")
                {
                    Burns = new HashSet<string>(),
                },
                new SavedConsumer(BuildableId.Of(Lonely), "Build_DroneStation_C")
                {
                    Burns = Fuel(),
                },
                new SavedConsumer(BuildableId.Of(Idle), "Build_DroneStation_C") { Burns = Fuel() },
            ],
            [new Connection(BuildableId.Of(Container), BuildableId.Of(Belt)), new Connection(BuildableId.Of(Belt), BuildableId.Of(Hub))],
            [])
        {
            Drones = TestDrones.EachWithADrone(
                TestDrones.Port(BuildableId.Of(Home)) with { Route = new SavedDroneRoute(BuildableId.Of(Hub), 3_000, 300) },
                TestDrones.Port(BuildableId.Of(Lonely)) with { Route = new SavedDroneRoute(BuildableId.Of(Hub), 3_000, 300) }),
        };
        CatalogCopy catalog = TestWorldSnapshot.Catalog with
        {
            DronePorts = [new CatalogDronePort("Build_DroneStation_C", 24_000, 6, [new(RocketFuel, 7_200)])],
        };
        SnapshotDocument snapshot = SnapshotDocument.FromJson(SnapshotDocument.Create(saved, catalog).ToJson());
        return SnapshotAnalysis.For(snapshot, new TestAnalysis().Into(Belt, RocketFuel, 5.0 / 3).Build());
    }

    [Fact]
    public void Every_drone_port_where_drones_refuel_or_none_does_is_a_finding_with_its_fuel()
    {
        Assert.Equal(
            new Dictionary<string, string> { [Hub] = RocketFuel, [Lonely] = RocketFuel, [Idle] = RocketFuel },
            Analysis.DronePorts.ToDictionary(port => port.Id, port => port.Fuel));
    }

    [Fact]
    public void A_drone_port_fed_by_a_belt_gets_all_the_fuel_its_drones_burn()
    {
        DronePortFinding hub = Assert.Single(Analysis.DronePorts, port => port.Id == Hub);

        Assert.Equal((1.6667, 1.6667), (hub.Burns, hub.Supplied));
    }

    [Fact]
    public void A_drone_port_nothing_feeds_gets_no_fuel()
    {
        DronePortFinding lonely = Assert.Single(Analysis.DronePorts, port => port.Id == Lonely);

        Assert.Equal((1.6667, 0.0), (lonely.Burns, lonely.Supplied));
    }

    [Fact]
    public void A_drone_port_where_no_drone_refuels_says_so_and_burns_nothing()
    {
        DronePortFinding idle = Assert.Single(Analysis.DronePorts, port => port.Id == Idle);

        Assert.Equal((true, (double?)null, 0.0), (idle.NoDroneRefuels, idle.Burns, idle.Supplied));
    }

    [Fact]
    public void Drone_ports_are_listed_worst_first_and_those_where_no_drone_refuels_last()
    {
        Assert.Equal([Lonely, Hub, Idle], Analysis.DronePorts.Select(port => port.Id));
    }
}
