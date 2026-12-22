using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class RoundTripTests
{
    private static Vehicle Hauler(VehiclePathLayout layout) => Assert.Single(layout.Vehicles);

    [Fact]
    public void A_vehicles_round_trip_is_the_time_between_docks_at_its_first_stop()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Line("a", "b", "a")
            .Station("in", "a").Station("out", "b")
            .Record("in", "hauler", 64.2m).Record("out", "hauler", 64.1m)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Equal(64.2m, layout.RoundTripSecondsOf(Hauler(layout)));
    }

    [Fact]
    public void A_stop_where_the_vehicle_hasnt_docked_twice_yet_leaves_the_round_trip_to_the_next_stop()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Line("a", "b", "a")
            .Station("in", "a").Station("out", "b")
            .Record("in", "hauler", 0).Record("out", "hauler", 48.9m)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Equal(48.9m, layout.RoundTripSecondsOf(Hauler(layout)));
    }

    [Fact]
    public void A_station_visited_once_a_lap_gives_the_round_trip_before_one_visited_twice()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Line("a", "b", "a", "c", "a")
            .Station("in", "a").Station("out", "b").Station("far", "c")
            .Record("in", "hauler", 40).Record("out", "hauler", 81).Record("far", "hauler", 82)
            .Vehicle("hauler", "a", "b", "a", "c")
            .Build();

        Assert.Equal(81m, layout.RoundTripSecondsOf(Hauler(layout)));
    }

    [Fact]
    public void Without_a_station_visited_once_a_lap_the_time_between_docks_counts_once_per_visit()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Line("a", "b", "a", "c", "a")
            .Station("in", "a").Station("out", "b")
            .Record("in", "hauler", 40).Record("out", "hauler", 0)
            .Vehicle("hauler", "a", "b", "a", "c")
            .Build();

        Assert.Equal(80m, layout.RoundTripSecondsOf(Hauler(layout)));
    }

    [Fact]
    public void Another_vehicles_record_doesnt_count()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder()
            .Line("a", "b", "a")
            .Station("in", "a")
            .Record("in", "someone else", 30)
            .Vehicle("hauler", "a", "b")
            .Build();

        Assert.Null(layout.RoundTripSecondsOf(Hauler(layout)));
    }

    [Fact]
    public void A_stop_is_the_truck_station_docking_at_its_node()
    {
        VehiclePathLayout layout = new VehiclePathLayoutBuilder().Line("a", "b").Station("in", "a").Build();

        Assert.Equal(("in", null), (layout.StationAt(BuildableId.Of("a"))?.Name, layout.StationAt(BuildableId.Of("b"))));
    }
}
