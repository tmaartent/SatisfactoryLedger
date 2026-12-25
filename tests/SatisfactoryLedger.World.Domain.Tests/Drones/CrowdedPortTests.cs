using SatisfactoryLedger.World.Domain.Drones;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Drones;

[Trait("Rule", "BR-A31")]
public class CrowdedPortTests
{
    private static readonly BuildableId Hub = BuildableId.Of("hub");
    private static readonly ItemId OneMetreASecond = ItemId.Of("Desc_Slow_C");
    private static readonly ItemId TwoMetresASecond = ItemId.Of("Desc_Fast_C");
    private static readonly ItemId WithoutASpeed = ItemId.Of("Desc_Coal_C");

    private static readonly Dictionary<ItemId, decimal> Speeds = new() { [OneMetreASecond] = 1, [TwoMetresASecond] = 2 };

    private static DronePort Port(BuildableId id, BuildableId? pairedWith, decimal metres, ItemId? fuelInSlot = null, string? name = null) =>
        new(id, name ?? id.Id, new PointInMetres(0, 0, 0))
        {
            HasPowerLine = true,
            CanRefuel = true,
            HasCargoToSend = true,
            FuelInSlot = fuelInSlot,
            Route = pairedWith is { } paired ? new DroneRoute(paired, metres, 10_000) : null,
        };

    private static DronePort FromTo(string home, decimal metres, string? name = null) => Port(BuildableId.Of(home), Hub, metres, name: name);

    private static DroneLayout Layout(DronePort hub, params (DronePort Home, ItemId? Fuel)[] flying) =>
        new(
            [hub, .. flying.Select(flight => flight.Home).Where(home => home.Id != hub.Id)],
            [.. flying.Select(flight => new Drone(BuildableId.Of($"{flight.Home.Id.Id}'s drone"), flight.Home.Id) { Fuel = flight.Fuel })])
        {
            FuelMetresPerSecond = Speeds,
        };

    private static double PercentAtTheHub(Drone itsOnlyDrone, ItemId? inTheHomeSlot = null, ItemId? inTheHubsSlot = null) =>
        new DroneLayout([Port(Hub, null, 0, inTheHubsSlot), Port(itsOnlyDrone.Home, Hub, 51, inTheHomeSlot)], [itsOnlyDrone]) { FuelMetresPerSecond = Speeds }
            .DockUseOf(Hub).Percent;

    private static string? WhyNotChecked(RiskReport<DroneRiskKind, DroneRisk> report) =>
        report.Kinds.Single(kind => kind.Kind == DroneRiskKind.CrowdedPort).NotCheckedBecause;

    [Theory]
    [InlineData(52, false)]
    [InlineData(51, false)]
    [InlineData(50, true)]
    public void A_port_is_crowded_when_its_drones_its_own_included_ask_for_more_than_all_of_its_docks_time(int metres, bool isCrowded)
    {
        DronePort hub = Port(Hub, BuildableId.Of("a"), 0);
        DroneLayout layout = Layout(hub, (hub, OneMetreASecond), (FromTo("a", 51), OneMetreASecond), (FromTo("b", metres), OneMetreASecond));

        Assert.Equal(isCrowded ? [Hub] : [], DroneRisks.Find(layout).Risks.Select(risk => risk.Port));
    }

    [Fact]
    public void A_crowded_port_is_a_risk_of_every_drone_using_it_and_says_how_many_they_are_and_how_busy_its_dock_is()
    {
        DroneLayout layout = Layout(
            Port(Hub, null, 0), (FromTo("a", 0), OneMetreASecond), (FromTo("b", 0), OneMetreASecond), (FromTo("c", 102), TwoMetresASecond));

        DroneRisk risk = Assert.Single(DroneRisks.Find(layout).Risks);

        Assert.Equal((DroneRiskKind.CrowdedPort, Hub, false), (risk.Kind, risk.Port, risk.UnderThePort));
        Assert.Equal(["a's drone", "b's drone", "c's drone"], risk.Drones.Select(drone => drone.Id));
        Assert.Equal([new DesignRiskNumber("drones", Count: 3), new DesignRiskNumber("dock busy", Percent: 125)], risk.Numbers);
    }

    [Fact]
    public void A_drone_that_stays_home_asks_for_none_of_the_docks_time()
    {
        DronePort hub = Port(Hub, null, 0);

        DockUse use = Layout(hub, (hub, null), (FromTo("a", 51), OneMetreASecond)).DockUseOf(Hub);

        Assert.Equal((1, 25), (use.Drones, use.Percent));
        Assert.Empty(use.WithoutASpeed);
    }

    [Fact]
    public void The_speed_is_that_of_the_fuel_it_burns_then_of_the_fuel_it_has_energy_from_then_of_the_slot_where_it_refuels()
    {
        Drone drone = new(BuildableId.Of("the drone"), BuildableId.Of("home"));
        Drone withEnergyLeft = drone with { EnergyLeftMegajoules = new Dictionary<ItemId, decimal> { [WithoutASpeed] = 0, [TwoMetresASecond] = 10 } };
        const double slow = 25, fast = 100 / 3d;

        Assert.Equal(slow, PercentAtTheHub(withEnergyLeft with { Fuel = OneMetreASecond }, TwoMetresASecond), precision: 9);
        Assert.Equal(fast, PercentAtTheHub(withEnergyLeft, OneMetreASecond), precision: 9);
        Assert.Equal(slow, PercentAtTheHub(drone, OneMetreASecond, TwoMetresASecond), precision: 9);
        Assert.Equal(fast, PercentAtTheHub(drone, null, TwoMetresASecond), precision: 9);
    }

    [Fact]
    public void A_drone_with_energy_left_of_two_fuels_flies_at_the_speed_of_the_one_it_has_most_of()
    {
        Drone drone = new(BuildableId.Of("the drone"), BuildableId.Of("home"))
        {
            EnergyLeftMegajoules = new Dictionary<ItemId, decimal> { [TwoMetresASecond] = 10, [OneMetreASecond] = 20 },
        };

        Assert.Equal(25, PercentAtTheHub(drone));
    }

    [Fact]
    public void Each_port_used_by_a_drone_without_a_known_speed_is_not_checked_in_a_line_of_its_own_that_names_the_drone()
    {
        DroneLayout layout = Layout(
            Port(Hub, null, 0, name: "Iron Hub"),
            (FromTo("a", 0, "Copper"), WithoutASpeed),
            (FromTo("b", 0, "Zinc"), OneMetreASecond),
            (FromTo("c", 0, ""), null));

        RiskReport<DroneRiskKind, DroneRisk> report = DroneRisks.Find(layout);

        Assert.Empty(report.Risks);
        Assert.Equal(
            [
                "Not checked at Copper: no speed is known for the fuel of the drone from Copper.",
                "Not checked at Iron Hub: no speed is known for the fuel of the drone from Copper, and no fuel is known for the drone from a port without a name.",
                "Not checked at a port without a name: no fuel is known for the drone from a port without a name.",
                "If the game file was imported before drone speeds were read, import it and then the save again.",
            ],
            (WhyNotChecked(report) ?? "").Split('\n'));
    }

    [Fact]
    public void A_port_whose_other_drones_alone_pass_100_percent_is_crowded_at_least_that_much_and_checked()
    {
        DroneLayout layout = Layout(
            Port(Hub, null, 0, name: "Iron Hub"),
            (FromTo("a", 0), OneMetreASecond),
            (FromTo("b", 0), OneMetreASecond),
            (FromTo("c", 51), OneMetreASecond),
            (FromTo("d", 0, "Zinc"), null));

        RiskReport<DroneRiskKind, DroneRisk> report = DroneRisks.Find(layout);

        DroneRisk risk = Assert.Single(report.Risks);
        Assert.Equal(4, risk.Drones.Count);
        Assert.Equal([new DesignRiskNumber("drones", Count: 4), new DesignRiskNumber("dock busy, at least", Percent: 125)], risk.Numbers);
        Assert.Equal("Not checked at Zinc: no fuel is known for the drone from Zinc.", WhyNotChecked(report));
    }

    [Fact]
    public void With_every_speed_known_the_kind_is_checked()
    {
        Assert.Null(WhyNotChecked(DroneRisks.Find(Layout(Port(Hub, null, 0), (FromTo("a", 0), OneMetreASecond)))));
    }

    [Fact]
    public void A_crowded_port_delays_and_comes_before_a_flight_with_nothing_to_carry()
    {
        DroneLayout layout = Layout(
            Port(Hub, null, 0) with { HasCargoToSend = false },
            (FromTo("a", 0) with { HasCargoToSend = false }, OneMetreASecond),
            (FromTo("b", 0), OneMetreASecond),
            (FromTo("c", 0), OneMetreASecond));

        Assert.Equal([DroneRiskKind.CrowdedPort, DroneRiskKind.NothingToCarry], DroneRisks.Find(layout).Risks.Select(risk => risk.Kind));
        Assert.Equal(DroneRiskOrder.DelaysOrWastes, DroneRiskKinds.Of(DroneRiskKind.CrowdedPort).Order);
    }
}
