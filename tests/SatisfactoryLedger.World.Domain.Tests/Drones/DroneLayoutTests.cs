using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Drones;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Drones;

public class DroneLayoutTests
{
    private static readonly DroneTripCost Cost = new(24_000, 6);
    private static readonly ItemId RocketFuel = ItemId.Of("Desc_PackagedRocketFuel_C");
    private static readonly Rate RoutePerMinute = Rate.Of(5, 3);
    private static readonly BuildableId Home = BuildableId.Of("home");
    private static readonly BuildableId Hub = BuildableId.Of("hub");
    private static readonly BuildableId OtherHome = BuildableId.Of("other home");

    private static DronePort Port(BuildableId id, BuildableId? pairedWith = null, string? name = null, decimal? latestTripSeconds = 300) =>
        new(id, name ?? id.Id, new PointInMetres(0, 0, 0))
        {
            Route = pairedWith is { } paired ? new DroneRoute(paired, 3_000, latestTripSeconds) : null,
        };

    private static Drone DroneOf(BuildableId home) => new(BuildableId.Of($"{home.Id}'s drone"), home);

    [Fact]
    public void A_drone_whose_port_is_paired_flies_from_its_home_port_to_the_paired_one()
    {
        var layout = new DroneLayout([Port(Home, pairedWith: Hub), Port(Hub)], [DroneOf(Home)]);

        DroneFlight? flight = layout.FlightOf(DroneOf(Home));

        Assert.Equal((Home, Hub), (flight?.Home, flight?.Paired));
    }

    [Fact]
    public void A_paired_drone_that_never_made_a_trip_has_a_flight_too()
    {
        var layout = new DroneLayout([Port(Home, pairedWith: Hub, latestTripSeconds: null), Port(Hub)], [DroneOf(Home)]);

        Assert.Equal(Hub, layout.FlightOf(DroneOf(Home))?.Paired);
    }

    [Fact]
    public void A_drone_whose_port_has_no_pairing_has_no_flight()
    {
        var layout = new DroneLayout([Port(Home), Port(Hub)], [DroneOf(Home)]);

        Assert.Null(layout.FlightOf(DroneOf(Home)));
    }

    [Fact]
    public void A_pairing_without_a_drone_brings_no_drone_to_either_port()
    {
        var layout = new DroneLayout([Port(Home, pairedWith: Hub), Port(Hub)], []);

        Assert.Empty(layout.DronesUsing(Home));
        Assert.Empty(layout.DronesUsing(Hub));
    }

    [Fact]
    public void Two_ports_flying_to_each_other_have_a_flight_each_way_and_both_drones_use_both()
    {
        Drone there = DroneOf(Home);
        Drone back = DroneOf(Hub);
        var layout = new DroneLayout([Port(Home, pairedWith: Hub), Port(Hub, pairedWith: Home)], [there, back]);

        Assert.Equal((Home, Hub), (layout.FlightOf(there)?.Home, layout.FlightOf(there)?.Paired));
        Assert.Equal((Hub, Home), (layout.FlightOf(back)?.Home, layout.FlightOf(back)?.Paired));
        Assert.Equal([there, back], layout.DronesUsing(Home));
        Assert.Equal([there, back], layout.DronesUsing(Hub));
    }

    [Fact]
    public void The_drones_using_a_port_are_its_own_and_those_flying_there()
    {
        Drone own = DroneOf(Hub);
        Drone visitor = DroneOf(Home);
        var layout = new DroneLayout([Port(Hub), Port(Home, pairedWith: Hub), Port(OtherHome)], [own, visitor, DroneOf(OtherHome)]);

        Assert.Equal([visitor, own], layout.DronesUsing(Hub));
        Assert.Equal([visitor], layout.DronesUsing(Home));
    }

    [Fact]
    public void Drones_are_in_the_order_of_their_home_ports_names_then_the_paired_ones_a_port_without_a_name_last()
    {
        BuildableId nameless = BuildableId.Of("1"), toIron = BuildableId.Of("2"), copper = BuildableId.Of("3"), toCopper = BuildableId.Of("4");
        var layout = new DroneLayout(
            [Port(nameless, name: ""), Port(toIron, toCopper, "iron Hub"), Port(copper, name: "Copper"), Port(toCopper, copper, "Iron Hub")],
            [DroneOf(nameless), DroneOf(toIron), DroneOf(copper), DroneOf(toCopper)]);

        Assert.Equal([copper, toCopper, toIron, nameless], layout.Drones.Select(drone => drone.Home));
    }

    [Fact]
    public void A_drone_whose_home_port_the_layout_doesnt_hold_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new DroneLayout([Port(Hub)], [DroneOf(Home)]));
    }

    private static IReadOnlyDictionary<BuildableId, FuelBurn> FuelBurns(BuildableId[] homes, params BuildableId[] fuelled) =>
        FuelBurns(RocketFuel, [.. homes.Select(home => Port(home, pairedWith: Hub))], homes, fuelled);

    private static IReadOnlyDictionary<BuildableId, FuelBurn> FuelBurns(ItemId fuel, DronePort[] homePorts, BuildableId[] homes, params BuildableId[] fuelled) =>
        new DroneLayout(
            [.. homePorts.Append(Port(Hub)).Select(port => port with { FuelInSlot = fuelled.Contains(port.Id) ? fuel : null })],
            [.. homes.Select(DroneOf)])
            .FuelBurns(Cost, item => item == RocketFuel ? 7_200 : null);

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_whose_home_port_has_no_fuel_refuels_at_the_port_it_is_paired_with()
    {
        Assert.Equal(new Dictionary<BuildableId, FuelBurn> { [Hub] = new FuelBurn.Known(RoutePerMinute) }, FuelBurns([Home], Hub));
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_with_fuel_at_both_ports_refuels_at_home_and_leaves_the_other_one_where_no_drone_refuels()
    {
        var burns = FuelBurns([Home, OtherHome], Home, OtherHome, Hub);

        Assert.Equal((new FuelBurn.Known(RoutePerMinute), new FuelBurn.NoOneRefuels.NoDroneRefuels()), (burns[Home], burns[Hub]));
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_fuelled_port_without_drones_is_one_where_no_drone_refuels()
    {
        Assert.Equal(new Dictionary<BuildableId, FuelBurn> { [Hub] = new FuelBurn.NoOneRefuels.NoDroneRefuels() }, FuelBurns([], Hub));
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_port_where_several_drones_refuel_burns_for_all_of_them()
    {
        Assert.Equal(new FuelBurn.Known(RoutePerMinute * 2), FuelBurns([Home, OtherHome], Hub)[Hub]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_with_no_fuel_at_either_port_burns_nothing_the_save_can_tell()
    {
        Assert.Empty(FuelBurns([Home]));
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_port_where_a_drone_without_a_recorded_trip_refuels_burns_an_unknown_rate()
    {
        var burns = FuelBurns(RocketFuel, [Port(Home, Hub), Port(OtherHome, Hub, latestTripSeconds: null)], [Home, OtherHome], Hub);

        Assert.Equal(new FuelBurn.NotKnown(), burns[Hub]);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_port_whose_fuel_the_catalog_has_no_energy_for_burns_an_unknown_rate()
    {
        Assert.Equal(new FuelBurn.NotKnown(), FuelBurns(ItemId.Of("Desc_IronPlate_C"), [Port(Home, Hub)], [Home], Home)[Home]);
    }
}
