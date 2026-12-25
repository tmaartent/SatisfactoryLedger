using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Drones;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

public class DronesInTheSnapshotTests
{
    private const string RocketFuel = "Desc_PackagedRocketFuel_C";
    private const string Battery = "Desc_Battery_C";
    private const string Turbofuel = "Desc_TurboFuel_C";
    private static readonly BuildableId Home = BuildableId.Of("Persistent_Level:PersistentLevel.Build_DroneStation_C_1");
    private static readonly BuildableId Hub = BuildableId.Of("Persistent_Level:PersistentLevel.Build_DroneStation_C_2");
    private static readonly BuildableId FuelBelt = BuildableId.Of("Persistent_Level:PersistentLevel.Build_ConveyorBeltMk1_C_1");
    private static readonly BuildableId CargoBelt = BuildableId.Of("Persistent_Level:PersistentLevel.Build_ConveyorBeltMk1_C_2");
    private static readonly BuildableId Drone = BuildableId.Of("Persistent_Level:PersistentLevel.BP_DroneTransport_C_1");

    private static SnapshotDocument World(SavedDrones drones, params SavedBuildable[] buildables)
    {
        var saved = new SavedWorld(new SaveInfo("Drones", 517554, new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc)), buildables, [], []) { Drones = drones };
        CatalogCopy catalog = TestWorldSnapshot.Catalog with
        {
            DronePorts = [new CatalogDronePort(TestDrones.PortClass, 24_000, 6, [new(RocketFuel, 7_200, 75), new(Battery, 6_000, 75), new(Turbofuel, 1_500), new("Desc_PackagedIonizedFuel_C", 10_000, 100)])],
        };
        return SnapshotDocument.FromJson(SnapshotDocument.Create(saved, catalog).ToJson());
    }

    [Fact]
    public void A_snapshot_keeps_every_fact_about_a_drone_port()
    {
        SavedDronePort saved = new(Home, TestDrones.PortClass, "Iron Hub", new PointInMetres(1, 2, 3), 90.004)
        {
            HasPowerLine = true,
            FuelInSlot = [RocketFuel],
            FuelBelt = FuelBelt,
            CargoBelt = CargoBelt,
            ToSend = new Dictionary<string, decimal> { ["Desc_IronPlate_C"] = 400 },
            Route = new SavedDroneRoute(Hub, 3_000, 300),
        };

        var port = Assert.Single(World(new SavedDrones([saved], [])).Drones!.Ports);

        Assert.Equal((Home.Id, "Iron Hub", 90, true), (port.Id, port.Name, port.Yaw, port.HasPowerLine));
        Assert.Equal((100, 200, 300), (port.Place.X, port.Place.Y, port.Place.Z));
        Assert.Equal((FuelBelt.Id, CargoBelt.Id), (port.FuelBelt, port.CargoBelt));
        Assert.Equal([RocketFuel], port.FuelInSlot);
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronPlate_C"] = 400 }, port.ToSend);
        Assert.Equal(new DroneRouteDocument(Hub.Id, 3_000, 300), port.Route);
    }

    [Fact]
    public void A_snapshot_keeps_a_drones_fuel_its_energy_left_and_where_it_is_queueing()
    {
        SavedDrone saved = new(Drone, Home)
        {
            Fuel = RocketFuel,
            EnergyLeftMegajoules = new Dictionary<string, decimal> { [RocketFuel] = 66_174.58m },
            Queueing = new SavedQueueing(Hub, 594.96m),
        };

        DroneDocument drone = Assert.Single(World(new SavedDrones([], [saved])).Drones!.Drones);

        Assert.Equal((Drone.Id, Home.Id, RocketFuel), (drone.Id, drone.Home, drone.Fuel));
        Assert.Equal(new Dictionary<string, decimal> { [RocketFuel] = 66_174.58m }, drone.EnergyLeftMegajoules);
        Assert.Equal(new QueueingDocument(Hub.Id, 594.96m), drone.Queueing);
    }

    [Fact]
    public void A_snapshot_of_a_world_without_drones_says_it_has_none()
    {
        DroneLayoutDocument? drones = World(SavedDrones.None).Drones;

        Assert.NotNull(drones);
        Assert.Empty(drones.Ports);
        Assert.Empty(drones.Drones);
    }

    [Fact]
    public void A_stored_snapshot_from_before_drones_were_read_doesnt_hold_them()
    {
        Assert.Null(SnapshotDocument.FromJson(File.ReadAllText("Fixtures/RailTestWorldSnapshotV17.json")).Drones);
    }

    [Fact]
    public void A_snapshot_copies_the_energy_and_the_known_speed_of_every_fuel_a_drone_or_a_port_without_belts_holds()
    {
        SavedDrones drones = new(
            [TestDrones.Port(Home) with { FuelInSlot = [RocketFuel] }],
            [new SavedDrone(Drone, Home) { Fuel = Battery, EnergyLeftMegajoules = new Dictionary<string, decimal> { [Turbofuel] = 10 } }]);

        var port = Assert.Single(World(drones).DronePorts!);

        Assert.Equal(new Dictionary<string, decimal> { [Battery] = 6_000, [RocketFuel] = 7_200, [Turbofuel] = 1_500 }, port.Fuels);
        Assert.Equal(new Dictionary<string, decimal> { [Battery] = 75, [RocketFuel] = 75 }, port.FuelMetresPerSecond);
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void The_speeds_in_a_snapshot_reach_the_job_and_one_that_copied_none_leaves_its_ports_not_checked()
    {
        SavedDrones drones = new(
            [TestDrones.Port(Home) with { Route = new SavedDroneRoute(Hub, 3_000, 300) }, TestDrones.Port(Hub)],
            [new SavedDrone(Drone, Home) { Fuel = Battery }]);
        SnapshotDocument snapshot = World(drones);
        SnapshotDocument withoutSpeeds = snapshot with { DronePorts = [.. snapshot.DronePorts!.Select(port => port with { FuelMetresPerSecond = null })] };

        Assert.Null(WhyCrowdingIsntChecked(snapshot));
        Assert.Contains("import it and then the save again", WhyCrowdingIsntChecked(withoutSpeeds), StringComparison.Ordinal);
        Assert.Contains("import it and then the save again", WhyCrowdingIsntChecked(snapshot with { DronePorts = null }), StringComparison.Ordinal);
    }

    private static string? WhyCrowdingIsntChecked(SnapshotDocument snapshot) =>
        DronesResult.Compute(DronesDocument.From(SnapshotDocument.FromJson(snapshot.ToJson())))
            .DroneRisks.Kinds.Single(kind => kind.Kind == DroneRiskKind.CrowdedPort).NotCheckedBecause;

    [Fact]
    public void A_drone_port_without_belts_is_a_building_on_the_map()
    {
        SavedDronePort port = new(Home, TestDrones.PortClass, "", new PointInMetres(1, 2, 3), 90);

        MapBuilding building = Assert.Single(WorldMap.For(World(new SavedDrones([port], [])), null).Consumers);

        Assert.Equal((Home.Id, TestDrones.PortClass, 100, 200, 300, 90), (building.Id, building.ClassName, building.Position.X, building.Position.Y, building.Position.Z, building.Yaw));
    }

    [Fact]
    public void A_drone_port_with_belts_is_on_the_map_once()
    {
        SnapshotDocument snapshot = World(
            TestDrones.EachWithADrone(TestDrones.Port(Home)),
            new SavedConsumer(Home, TestDrones.PortClass) { Position = new SavedPosition(0, 0, 0) });

        Assert.Single(WorldMap.For(snapshot, null).Consumers);
    }
}
