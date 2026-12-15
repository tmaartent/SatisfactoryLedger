using SatisfactoryLedger.World.Domain.Rails;

using static SatisfactoryLedger.World.Tests.RailTestWorld;

namespace SatisfactoryLedger.World.Tests;

public class RailTestWorldTests
{
    public static TheoryData<string> Signs =>
    [
        "A1 Wrong", "A1 Right", "A2 Wrong", "A2 Right", "A3 Wrong", "A3 Right", "A4 Wrong", "A4 Right", "A5 Wrong", "A5 Right",
        "A7 Wrong", "A7 Right", "A8 Wrong. This is the closest they get without snapping", "A8 Right", "A9 Wrong", "A9 Right", "A10 Wrong", "A10 Right",
        "A11 Wrong", "A11 Right", "A12 Wrong", "A12 Right", "A13 Wrong", "A13 Right", "A14 Wrong", "A14 Right", "A15 Wrong", "A15 Right",
        "T1 Wrong", "T1 Right", "T2 Wrong", "T2 Right", "T4 Wrong", "T4 Right", "T5 Wrong", "T5 Right", "T6 Wrong", "T7", "G3",
    ];

    [Theory]
    [MemberData(nameof(Signs))]
    public void An_item_s_sign_finds_its_rail_network(string sign)
    {
        Assert.NotEmpty(Network(sign).Tracks);
    }

    [Fact]
    public void Each_sign_finds_a_rail_network_of_its_own()
    {
        Assert.Equal(Signs.Count, Signs.Select(sign => Network(sign.Data)).Distinct().Count());
    }

    [Fact]
    public void Two_signals_built_facing_into_the_track_between_them_observe_that_track_s_block()
    {
        List<Signal> signals = SignalsOn(Network("A1 Wrong"));

        Assert.Equal(2, signals.Count);
        Assert.Single(signals.Select(signal => Layout.BlockOf(TrackOf(signal.Observed[0]))).Distinct());
        Assert.All(signals, signal => Assert.NotEqual(Layout.BlockOf(TrackOf(signal.Observed[0])), Layout.BlockOf(TrackOf(signal.Guarded[0]))));
    }

    [Fact]
    public void A_signal_left_after_its_track_was_removed_reads_with_no_track_ends()
    {
        PointInMetres sign = SignAt("A6 Wrong");
        Signal signal = Layout.Signals.Where(signal => signal.StandsAt is not null).MinBy(signal => signal.StandsAt!.DistanceTo(sign))!;

        Assert.Equal((0, 0), (signal.Guarded.Count, signal.Observed.Count));
    }

    [Fact]
    public void The_reader_station_s_platforms_read_as_freight_fluid_and_empty()
    {
        Assert.Equal(
            [("Train Station 54", PlatformKind.Freight), ("Train Station 55", PlatformKind.Fluid), ("Train Station 56", PlatformKind.Empty)],
            Layout.Networks.SelectMany(network => network.Stations)
                .Where(station => station.Name is "Train Station 54" or "Train Station 55" or "Train Station 56")
                .Select(station => (station.Name, Assert.Single(station.Platforms).Kind))
                .OrderBy(station => station.Name, StringComparer.Ordinal));
    }

    [Fact]
    public void Buffer_stops_close_the_ends_built_closed_and_none_the_ends_left_open()
    {
        Assert.Equal((0, true), (BufferStopsOn(Network("A7 Wrong")).Count, BufferStopsOn(Network("A7 Right")).Count > 0));
        Assert.All(Layout.BufferStops, stop => Assert.False(Layout.IsJoined(stop.End)));
    }

    [Fact]
    public void Two_trains_in_a_passing_lane_read_with_their_wagons_between_two_locomotives_and_opposite_timetables()
    {
        List<Train> trains = [.. Layout.TrainsStoppingOn(Network("T2 Wrong"))];

        Assert.Equal(2, trains.Count);
        Assert.All(trains, train => Assert.Equal(
            [VehicleKind.Locomotive, VehicleKind.FreightWagon, VehicleKind.FreightWagon, VehicleKind.FreightWagon, VehicleKind.Locomotive],
            train.Vehicles.Select(vehicle => vehicle.Kind)));
        Assert.All(trains, train => Assert.True(train.IsTwoHeaded));
        Assert.Equal(trains[0].Timetable, trains[1].Timetable.Reverse());
    }

    [Fact]
    public void A_two_headed_train_reads_with_a_locomotive_at_each_end_facing_out()
    {
        Train train = Assert.Single(Layout.TrainsStoppingOn(Network("A13 Right")));

        Assert.Equal(
            [(VehicleKind.Locomotive, false), (VehicleKind.Locomotive, true)],
            train.Vehicles.Select(vehicle => (vehicle.Kind, vehicle.FacesBackwards)));
    }

    [Fact]
    public void A_train_whose_only_locomotive_is_at_the_rear_reads_with_its_wagon_first()
    {
        Train train = Assert.Single(Layout.TrainsStoppingOn(Network("T6 Wrong")), train => train.Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.FreightWagon));

        Assert.Equal([VehicleKind.FreightWagon, VehicleKind.Locomotive], train.Vehicles.Select(vehicle => vehicle.Kind));
    }

    private static List<Signal> SignalsOn(RailNetwork network) =>
        [.. Layout.Signals.Where(signal => signal.Guarded.Concat(signal.Observed).Any(end => network.Tracks.Any(track => track.Id == end.Track)))];

    private static List<BufferStop> BufferStopsOn(RailNetwork network) =>
        [.. Layout.BufferStops.Where(stop => network.Tracks.Any(track => track.Id == stop.End.Track))];

    private static Track TrackOf(TrackEnd end) => Layout.Tracks.Single(track => track.Id == end.Track);
}
