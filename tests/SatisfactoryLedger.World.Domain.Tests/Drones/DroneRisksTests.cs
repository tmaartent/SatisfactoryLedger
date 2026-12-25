using SatisfactoryLedger.World.Domain.Drones;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Drones;

[Trait("Rule", "BR-A31")]
public class DroneRisksTests
{
    private static readonly BuildableId Home = BuildableId.Of("home");
    private static readonly BuildableId Hub = BuildableId.Of("hub");
    private static readonly BuildableId OtherHome = BuildableId.Of("other home");

    private static DronePort Port(BuildableId id, BuildableId? pairedWith = null, bool power = true, string? name = null) =>
        new(id, name ?? id.Id, new PointInMetres(0, 0, 0))
        {
            HasPowerLine = power,
            CanRefuel = true,
            HasCargoToSend = true,
            Route = pairedWith is { } paired ? new DroneRoute(paired, 3_000, 300) : null,
        };

    private static Drone DroneOf(BuildableId home) => new(BuildableId.Of($"{home.Id}'s drone"), home);

    private static RiskReport<DroneRiskKind, DroneRisk> Find(DronePort[] ports, params BuildableId[] homes) =>
        DroneRisks.Find(new DroneLayout(ports, [.. homes.Select(DroneOf)]));

    private static void Expect(DroneRisk risk, DroneRiskKind kind, BuildableId port, BuildableId[] onTheDronesOf, bool underThePort)
    {
        Assert.Equal((kind, port, underThePort), (risk.Kind, risk.Port, risk.UnderThePort));
        Assert.Equal(onTheDronesOf.Select(home => DroneOf(home).Id), risk.Drones);
    }

    [Fact]
    public void Two_powered_ports_with_a_drone_flying_between_them_have_no_risk()
    {
        Assert.Empty(Find([Port(Home, pairedWith: Hub), Port(Hub)], Home).Risks);
    }

    [Theory]
    [InlineData(false, true, "home")]
    [InlineData(true, false, "hub")]
    public void A_port_without_a_power_line_is_a_risk_of_the_drone_that_uses_it_at_either_end(bool homePower, bool hubPower, string without)
    {
        var report = Find([Port(Home, pairedWith: Hub, homePower), Port(Hub, power: hubPower)], Home);

        Expect(Assert.Single(report.Risks), DroneRiskKind.PortWithoutPower, BuildableId.Of(without), [Home], underThePort: false);
    }

    [Fact]
    public void A_port_without_a_power_line_that_no_drone_uses_is_no_risk()
    {
        Assert.Empty(Find([Port(Home, pairedWith: Hub), Port(Hub), Port(OtherHome, power: false)], Home).Risks);
    }

    [Fact]
    public void One_ports_missing_power_is_one_risk_of_every_drone_that_uses_it_its_own_and_those_flying_there()
    {
        var report = Find([Port(Home, Hub), Port(OtherHome, Hub), Port(Hub, Home, power: false)], Home, OtherHome, Hub);

        Expect(Assert.Single(report.Risks), DroneRiskKind.PortWithoutPower, Hub, [Home, Hub, OtherHome], underThePort: false);
    }

    [Fact]
    public void Missing_power_where_a_drone_stays_home_is_a_risk_of_the_drones_flying_there_and_under_the_port_for_its_own()
    {
        var report = Find([Port(Home, Hub), Port(Hub, power: false)], Home, Hub);

        Expect(report.Risks[0], DroneRiskKind.PortWithoutPower, Hub, [Home], underThePort: true);
    }

    [Fact]
    public void A_drone_whose_home_port_has_no_pairing_is_a_risk_under_its_port_and_not_of_the_drones_flying_there()
    {
        var report = Find([Port(Home, Hub), Port(Hub)], Home, Hub);

        Expect(Assert.Single(report.Risks), DroneRiskKind.DroneWithoutPairing, Hub, [], underThePort: true);
    }

    [Fact]
    public void A_pairing_at_a_port_no_drone_uses_is_a_risk_under_that_port()
    {
        var report = Find([Port(Home, Hub), Port(Hub), Port(OtherHome, Hub)], Home);

        Expect(Assert.Single(report.Risks), DroneRiskKind.PairingWithoutDrone, OtherHome, [], underThePort: true);
    }

    [Fact]
    public void A_pairing_without_a_drone_of_its_own_at_a_port_another_ports_drone_serves_is_no_risk()
    {
        Assert.Empty(Find([Port(Home, Hub), Port(Hub, Home)], Home).Risks);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void A_flight_is_without_fuel_only_when_neither_of_its_ports_can_refuel(bool atHome, bool atTheHub, bool isARisk)
    {
        var report = Find([Port(Home, Hub) with { CanRefuel = atHome }, Port(Hub) with { CanRefuel = atTheHub }], Home);

        ExpectOnlyWhen(isARisk, report, DroneRiskKind.NoFuelAtEitherPort);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void A_flight_has_nothing_to_carry_only_when_neither_of_its_ports_has_cargo_to_send(bool atHome, bool atTheHub, bool isARisk)
    {
        var report = Find([Port(Home, Hub) with { HasCargoToSend = atHome }, Port(Hub) with { HasCargoToSend = atTheHub }], Home);

        ExpectOnlyWhen(isARisk, report, DroneRiskKind.NothingToCarry);
    }

    [Fact]
    public void A_risk_of_a_flight_is_shown_on_every_drone_that_flies_it_and_not_on_others_at_the_same_port()
    {
        DronePort empty = Port(Home, Hub) with { CanRefuel = false }, emptyHub = Port(Hub) with { CanRefuel = false };
        Drone[] two = [DroneOf(Home), new Drone(BuildableId.Of("the second drone"), Home), DroneOf(OtherHome)];

        var report = DroneRisks.Find(new DroneLayout([empty, emptyHub, Port(OtherHome, Hub)], two));

        DroneRisk risk = Assert.Single(report.Risks);
        Assert.Equal((DroneRiskKind.NoFuelAtEitherPort, Home, false), (risk.Kind, risk.Port, risk.UnderThePort));
        Assert.Equal([two[0].Id, two[1].Id], risk.Drones);
    }

    [Fact]
    public void A_port_without_a_flight_has_no_risk_of_a_flight()
    {
        DronePort empty = Port(Home) with { CanRefuel = false, HasCargoToSend = false };

        Assert.Equal([DroneRiskKind.DroneWithoutPairing], Find([empty], Home).Risks.Select(risk => risk.Kind));
        Assert.Equal([DroneRiskKind.PairingWithoutDrone], Find([empty with { Route = new DroneRoute(Hub, 1, null) }, empty with { Id = Hub }]).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void Missing_fuel_comes_after_what_stops_the_drone_now_and_before_a_flight_for_nothing()
    {
        DronePort[] ports = [Port(Home, Hub), Port(Hub, power: false)];

        var report = Find([.. ports.Select(port => port with { CanRefuel = false, HasCargoToSend = false })], Home);

        Assert.Equal(
            [
                (DroneRiskKind.PortWithoutPower, DroneRiskOrder.StopsTheDrone),
                (DroneRiskKind.NoFuelAtEitherPort, DroneRiskOrder.StopsItLater),
                (DroneRiskKind.NothingToCarry, DroneRiskOrder.DelaysOrWastes),
            ],
            report.Risks.Select(risk => (risk.Kind, DroneRiskKinds.Of(risk.Kind).Order)));
    }

    private static void ExpectOnlyWhen(bool isARisk, RiskReport<DroneRiskKind, DroneRisk> report, DroneRiskKind kind)
    {
        if (!isARisk)
        {
            Assert.Empty(report.Risks);
            return;
        }

        Expect(Assert.Single(report.Risks), kind, Home, [Home], underThePort: false);
    }

    [Fact]
    public void Risks_are_in_the_rules_order_and_within_a_kind_by_the_name_of_the_port_they_are_about()
    {
        BuildableId zinc = BuildableId.Of("1"), nameless = BuildableId.Of("2"), copper = BuildableId.Of("3");
        var report = Find(
            [
                Port(zinc, name: "zinc", power: false),
                Port(nameless, name: "", power: false),
                Port(copper, name: "Copper", power: false),
                Port(OtherHome, pairedWith: Hub),
                Port(Hub),
            ],
            zinc,
            nameless,
            copper);

        Assert.Equal(
            [
                (DroneRiskKind.PortWithoutPower, copper),
                (DroneRiskKind.PortWithoutPower, zinc),
                (DroneRiskKind.PortWithoutPower, nameless),
                (DroneRiskKind.DroneWithoutPairing, copper),
                (DroneRiskKind.DroneWithoutPairing, zinc),
                (DroneRiskKind.DroneWithoutPairing, nameless),
                (DroneRiskKind.PairingWithoutDrone, OtherHome),
            ],
            report.Risks.Select(risk => (risk.Kind, risk.Port)));
        Assert.Equal([3, 3, 1, 0, 0, 0], report.Kinds.Select(kind => kind.Count));
    }
}
