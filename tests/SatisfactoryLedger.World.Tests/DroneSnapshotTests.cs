using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A16")]
public class DroneSnapshotTests
{
    private const string RocketFuel = "Desc_PackagedRocketFuel_C";
    private static readonly BuildableId Home = BuildableId.Of("Persistent_Level:PersistentLevel.Build_DroneStation_C_1");
    private static readonly BuildableId Hub = BuildableId.Of("Persistent_Level:PersistentLevel.Build_DroneStation_C_2");

    private static readonly CatalogCopy Catalog = TestWorldSnapshot.Catalog with
    {
        DronePorts = [new CatalogDronePort("Build_DroneStation_C", 24_000, 6, [new(RocketFuel, 7_200), new("Desc_Battery_C", 6_000)])],
    };

    private static SnapshotDocument World(bool fuelAtHome, bool fuelAtHub, decimal? latestTripSeconds = 300)
    {
        var saved = new SavedWorld(
            new SaveInfo("Drones", 517554, new DateTime(2026, 11, 7, 0, 0, 0, DateTimeKind.Utc)),
            [
                new SavedConsumer(Home, "Build_DroneStation_C")
                {
                    Burns = fuelAtHome ? new HashSet<string> { RocketFuel } : new HashSet<string>(),
                },
                new SavedProvider(Hub, "Build_DroneStation_C", Node: null, ClockSpeed.Percent(100))
                {
                    Burns = fuelAtHub ? new HashSet<string> { RocketFuel } : new HashSet<string>(),
                    Stock = new Dictionary<string, decimal>(),
                },
            ],
            [],
            [])
        {
            Drones = TestDrones.EachWithADrone(TestDrones.Port(Home) with { Route = new SavedDroneRoute(Hub, 3_000, latestTripSeconds) }),
        };
        return SnapshotDocument.FromJson(SnapshotDocument.Create(saved, Catalog).ToJson());
    }

    private static FuelBurn FuelBurnOf(SnapshotDocument snapshot, BuildableId id) =>
        snapshot.ToWorldGraph().Buildables.Single(buildable => buildable.Id == id) switch
        {
            Consumer consumer => consumer.FuelBurn,
            Provider provider => provider.FuelBurn,
            var other => throw new InvalidOperationException($"{other} is no drone port"),
        };

    [Fact]
    [Trait("Rule", "BR-A9")]
    public void A_port_that_unloads_is_a_station_whose_cargo_its_neighbours_can_tell()
    {
        Provider hub = Assert.IsType<Provider>(World(fuelAtHome: true, fuelAtHub: false).ToWorldGraph().Find(Hub));

        Assert.True(hub.IsStation);
    }

    [Fact]
    public void A_snapshot_copies_what_a_drone_trip_costs_and_the_energy_of_the_fuels_its_ports_hold()
    {
        DronePortDocument port = Assert.Single(World(fuelAtHome: true, fuelAtHub: false).DronePorts!);

        Assert.Equal(("Build_DroneStation_C", 24_000m, 6m), (port.Id, port.TripEnergyMegajoules, port.TripEnergyPerMetreMegajoules));
        Assert.Equal(new Dictionary<string, decimal> { [RocketFuel] = 7_200 }, port.Fuels);
    }

    [Fact]
    public void A_drone_port_with_fuel_in_its_slot_burns_what_its_drone_burns()
    {
        Assert.Equal(new FuelBurn.Known(Rate.Of(5, 3)), FuelBurnOf(World(fuelAtHome: true, fuelAtHub: false), Home));
    }

    [Fact]
    public void A_drone_whose_home_port_has_no_fuel_burns_at_the_hub_it_flies_to()
    {
        SnapshotDocument snapshot = World(fuelAtHome: false, fuelAtHub: true);

        Assert.Equal(new FuelBurn.Known(Rate.Of(5, 3)), FuelBurnOf(snapshot, Hub));
    }

    [Fact]
    public void A_fuelled_hub_whose_drone_refuels_at_home_is_a_port_where_no_drone_refuels()
    {
        Assert.Equal(new FuelBurn.NoOneRefuels.NoDroneRefuels(), FuelBurnOf(World(fuelAtHome: true, fuelAtHub: true), Hub));
    }

    [Fact]
    public void A_fuelled_port_whose_pairing_has_no_drone_is_a_port_where_no_drone_refuels()
    {
        SnapshotDocument snapshot = World(fuelAtHome: true, fuelAtHub: true);
        SnapshotDocument withoutDrones = snapshot with { Drones = snapshot.Drones! with { Drones = [] } };

        Assert.Equal(new FuelBurn.NoOneRefuels.NoDroneRefuels(), FuelBurnOf(withoutDrones, Home));
    }

    [Fact]
    public void A_drone_that_has_made_no_trip_yet_burns_an_unknown_rate_like_before()
    {
        Assert.Equal(new FuelBurn.NotKnown(), FuelBurnOf(World(fuelAtHome: true, fuelAtHub: false, latestTripSeconds: null), Home));
    }

    [Fact]
    public void A_snapshot_without_the_catalogs_drone_port_burns_an_unknown_rate_like_before()
    {
        var saved = SnapshotDocument.FromJson(World(fuelAtHome: true, fuelAtHub: false).ToJson()) with { DronePorts = null };

        Assert.Equal(new FuelBurn.NotKnown(), FuelBurnOf(saved, Home));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void A_snapshot_from_before_drones_were_read_says_the_same_about_what_its_drones_burn(bool fuelAtHome, bool fuelAtHub)
    {
        SnapshotDocument snapshot = World(fuelAtHome, fuelAtHub);
        SnapshotDocument before = TestDrones.AsBeforeDronesWereRead(snapshot);

        Assert.Equal(
            (FuelBurnOf(snapshot, fuelAtHome ? Home : Hub), new FuelBurn.Known(Rate.Of(5, 3))),
            (FuelBurnOf(before, fuelAtHome ? Home : Hub), FuelBurnOf(before, fuelAtHome ? Home : Hub)));
    }

    [Fact]
    public void Two_drones_at_one_port_burn_what_the_ports_one_route_takes()
    {
        SnapshotDocument snapshot = World(fuelAtHome: true, fuelAtHub: false);
        Contracts.Drones.DroneDocument drone = Assert.Single(snapshot.Drones!.Drones);
        SnapshotDocument withTwo = snapshot with { Drones = snapshot.Drones with { Drones = [drone, drone with { Id = "another" }] } };

        Assert.Equal(new FuelBurn.Known(Rate.Of(5, 3)), FuelBurnOf(withTwo, Home));
    }
}
