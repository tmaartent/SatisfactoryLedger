using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.Domain.Tests.GameObjects;

[Trait("Rule", "BR-A16")]
public class DronePortTests
{
    private static readonly ItemId RocketFuel = ItemId.Of("Desc_PackagedRocketFuel_C");
    private static readonly ItemId Battery = ItemId.Of("Desc_Battery_C");

    private static DronePort DronePort() =>
        Domain.GameObjects.DronePort.Create(DronePortId.Of("Build_DroneStation_C"), "Drone Port", 24_000, 6, [new DroneFuel(RocketFuel, 7_200)]);

    [Fact]
    public void A_drone_fuel_has_energy()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DroneFuel(RocketFuel, 0));
    }

    [Fact]
    public void A_drone_fuel_has_a_speed_above_zero_or_none()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DroneFuel(RocketFuel, 7_200, 0));
        Assert.Null(new DroneFuel(RocketFuel, 7_200).MetresPerSecond);
    }

    [Fact]
    public void A_trip_costs_energy()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Domain.GameObjects.DronePort.Create(DronePortId.Of("Build_DroneStation_C"), "Drone Port", 0, 6, []));
    }

    [Fact]
    public void A_drone_port_from_a_newer_game_file_takes_its_trip_cost_and_fuels()
    {
        DronePort stored = DronePort();
        stored.MarkNoLongerInGame();

        stored.UpdateFromGame(Domain.GameObjects.DronePort.Create(DronePortId.Of("Build_DroneStation_C"), "Drone Port", 20_000, 5,
            [new DroneFuel(Battery, 6_000, 75)]));

        Assert.Equal((20_000m, 5m, true), (stored.TripEnergyMegajoules, stored.TripEnergyPerMetreMegajoules, stored.IsInGame));
        Assert.Equal([new DroneFuel(Battery, 6_000, 75)], stored.Fuels);
    }
}
