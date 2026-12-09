using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class TrainTests
{
    private static Train Built(string vehicles) =>
        Assert.Single(new RailLayoutBuilder().Track("a").Train("Coal Express", vehicles).Build().Trains);

    [Fact]
    public void A_train_of_one_locomotive_is_16_m_long_and_not_two_headed()
    {
        Train train = Built("L>");

        Assert.Equal((16, false), (train.LengthMetres, train.IsTwoHeaded));
    }

    [Fact]
    public void A_train_with_a_locomotive_at_each_end_facing_out_is_two_headed()
    {
        Train train = Built("L> F F <L");

        Assert.Equal((64, true), (train.LengthMetres, train.IsTwoHeaded));
    }

    [Fact]
    public void A_train_whose_only_locomotive_faces_backwards_is_not_two_headed()
    {
        Train train = Built("<L F F");

        Assert.Equal((48, false), (train.LengthMetres, train.IsTwoHeaded));
    }

    [Fact]
    public void A_train_whose_locomotives_all_face_one_way_is_not_two_headed()
    {
        Assert.False(Built("L> L> F").IsTwoHeaded);
    }

    [Fact]
    public void A_trains_vehicles_keep_their_order_and_facing()
    {
        Assert.Equal(
            [(VehicleKind.Locomotive, false), (VehicleKind.FreightWagon, false), (VehicleKind.Locomotive, true)],
            Built("L> F <L").Vehicles.Select(vehicle => (vehicle.Kind, vehicle.FacesBackwards)));
    }

    [Fact]
    public void A_timetable_stops_at_train_stations_in_its_order()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("north").Track("south")
            .Station("Copper Hill", "north").Station("Coal Mine", "south")
            .Train("Coal Express", "L> F", "Coal Mine", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(["Coal Mine", "Copper Hill", "Coal Mine"], layout.TimetableOf(Assert.Single(layout.Trains)).Select(station => station?.Name));
    }

    [Fact]
    public void A_stop_at_a_train_station_no_longer_built_keeps_its_place_in_the_timetable()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("north")
            .Station("Copper Hill", "north")
            .Train("Coal Express", "L> F", "Copper Hill", "Dismantled")
            .Build();

        Assert.Equal(["Copper Hill", null], layout.TimetableOf(Assert.Single(layout.Trains)).Select(station => station?.Name));
    }
}
