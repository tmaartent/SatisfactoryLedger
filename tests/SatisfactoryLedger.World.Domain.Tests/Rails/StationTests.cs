using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class StationTests
{
    [Fact]
    public void A_train_station_and_its_platforms_belong_to_the_rail_network_their_tracks_are_in()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("b").Track("c").Line("a", "b", "c")
            .Track("spur")
            .Track("station").Track("platform").Line("spur", "station", "platform")
            .Station("Copper Hill", "station", ("freight", PlatformKind.Freight, "platform"))
            .Build();

        Assert.Empty(layout.Networks[0].Stations);
        Assert.Equal(["Copper Hill"], layout.Networks[1].Stations.Select(station => station.Name));
        Assert.Contains(layout.Networks[1].Tracks, track => track.Id.Id == "platform");
    }

    [Fact]
    public void A_track_end_joined_to_two_tracks_is_a_switch()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Build();

        Switch junction = Assert.Single(layout.Switches);
        Assert.Equal(new TrackEnd(BuildableId.Of("main"), 1), junction.End);
        Assert.Equal([new TrackEnd(BuildableId.Of("left"), 0), new TrackEnd(BuildableId.Of("right"), 0)], junction.Branches);
    }

    [Fact]
    public void Track_ends_joined_one_to_one_are_no_switches()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c").Build();

        Assert.Empty(layout.Switches);
    }

    [Fact]
    public void A_track_end_lies_at_the_end_of_its_curve_and_runs_out_of_the_track()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a", metres: 100).Track("b", metres: 50).Line("a", "b").Build();

        Assert.Equal(
            (new PointInMetres(150, 0, 0), new PointInMetres(1, 0, 0), new PointInMetres(0, 0, 0), new PointInMetres(-1, 0, 0)),
            (layout.PlaceOf(new TrackEnd(BuildableId.Of("b"), 1)).At, layout.PlaceOf(new TrackEnd(BuildableId.Of("b"), 1)).Outward,
             layout.PlaceOf(new TrackEnd(BuildableId.Of("a"), 0)).At, layout.PlaceOf(new TrackEnd(BuildableId.Of("a"), 0)).Outward));
    }

    [Fact]
    public void A_buffer_stop_closes_a_track_end_of_its_rail_network()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Line("a", "b").BufferStop("stop", "b", 1).Build();

        Assert.Equal(new TrackEnd(BuildableId.Of("b"), 1), Assert.Single(layout.BufferStops).End);
    }
}
