using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Drones;

namespace SatisfactoryLedger.World.Domain.Tests.Drones;

[Trait("Rule", "BR-A16")]
public class DroneRouteTests
{
    private static readonly DroneTripCost DronePort = new(24_000, 6);
    private static readonly BuildableId Hub = BuildableId.Of("hub");
    private const decimal RocketFuel = 7_200;

    [Fact]
    public void A_round_trip_costs_its_fixed_energy_plus_the_energy_of_every_metre_there_and_back()
    {
        var route = new DroneRoute(Hub, DistanceMetres: 3_000, LatestTripSeconds: 300);

        Assert.Equal(60_000m, route.TripEnergy(DronePort));
    }

    [Fact]
    public void A_drone_burns_a_trips_worth_of_fuel_as_often_as_its_latest_trip_took()
    {
        var route = new DroneRoute(Hub, DistanceMetres: 3_000, LatestTripSeconds: 300);

        Assert.Equal(Rate.Of(5, 3), route.FuelPerMinute(DronePort, RocketFuel));
    }

    [Fact]
    public void A_drone_whose_latest_trip_took_long_burns_little()
    {
        var route = new DroneRoute(Hub, DistanceMetres: 3_000, LatestTripSeconds: 30_000);

        Assert.Equal(Rate.Of(1, 60), route.FuelPerMinute(DronePort, RocketFuel));
    }

    [Fact]
    public void A_drone_between_two_ports_side_by_side_still_pays_the_fixed_cost()
    {
        var route = new DroneRoute(Hub, DistanceMetres: 0, LatestTripSeconds: 204);

        Assert.Equal(24_000m, route.TripEnergy(DronePort));
    }

    [Fact]
    public void A_trip_takes_time()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DroneRoute(Hub, DistanceMetres: 3_000, LatestTripSeconds: 0));
    }

    [Fact]
    public void A_fuel_has_energy()
    {
        var route = new DroneRoute(Hub, DistanceMetres: 3_000, LatestTripSeconds: 300);

        Assert.Throws<ArgumentOutOfRangeException>(() => route.FuelPerMinute(DronePort, 0));
    }
}
