using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;
using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedRailsTests
{
    private static readonly BuildableId StationTrack = Id("Build_RailroadTrackIntegrated_C_2147427751");
    private static readonly BuildableId OuterTrack = Id("Build_RailroadTrackIntegrated_C_2147409099");

    private static TrackEnd End(BuildableId track, int index) => new(track, index);

    [Fact]
    public void The_test_world_has_the_four_tracks_of_its_train_station_and_platforms()
    {
        Assert.Equal(4, Save.Rails.Tracks.Count);
    }

    [Fact]
    public void A_track_keeps_its_curve_from_one_track_end_to_the_other()
    {
        SavedTrack track = Assert.Single(Save.Rails.Tracks, track => track.Id == StationTrack);

        Assert.True(track.Curve.Count >= 2);
        Assert.Equal((253500, -190800), (Math.Round(track.Curve[0].Location.X), Math.Round(track.Curve[0].Location.Y)));
    }

    [Fact]
    public void Track_ends_that_meet_are_joined_once()
    {
        Assert.Equal(3, Save.Rails.Joins.Count);
        Assert.Contains(Save.Rails.Joins, join => (join.A, join.B) == (End(StationTrack, 0), End(OuterTrack, 1)) || (join.A, join.B) == (End(OuterTrack, 1), End(StationTrack, 0)));
    }

    [Fact]
    public void A_track_end_that_meets_nothing_is_joined_to_nothing()
    {
        Assert.DoesNotContain(Save.Rails.Joins, join => join.A == End(OuterTrack, 0) || join.B == End(OuterTrack, 0));
    }

    [Fact]
    public void Tracks_stay_out_of_the_world_graph()
    {
        Assert.DoesNotContain(Save.Buildables, buildable => Save.Rails.Tracks.Any(track => track.Id == buildable.Id));
    }

    [Fact]
    public void The_pipe_test_world_has_three_train_stations_each_with_two_tracks_joined()
    {
        Assert.Equal((6, 3), (PipeTestWorldSave.Rails.Tracks.Count, PipeTestWorldSave.Rails.Joins.Count));
    }

    [Fact]
    public void A_switchs_branches_keep_their_saved_order_left_to_right()
    {
        string main = LevelPath + "Build_RailroadTrack_C_3";
        string left = LevelPath + "Build_RailroadTrack_C_2";
        string right = LevelPath + "Build_RailroadTrack_C_1";
        SavedRails rails = SaveFileReader.RailsOf(SavedObjects(
        [
            TrackActor(right), TrackActor(left), TrackActor(main),
            TrackConnection(right + ".TrackConnection0", main + ".TrackConnection1"),
            TrackConnection(right + ".TrackConnection1"),
            TrackConnection(left + ".TrackConnection0", main + ".TrackConnection1"),
            TrackConnection(left + ".TrackConnection1"),
            TrackConnection(main + ".TrackConnection0"),
            TrackConnection(main + ".TrackConnection1", left + ".TrackConnection0", right + ".TrackConnection0"),
        ]));

        TrackEnd atTheSwitch = End(BuildableId.Of(main), 1);
        Assert.Equal(
            [BuildableId.Of(left), BuildableId.Of(right)],
            rails.Joins.Where(join => join.A == atTheSwitch || join.B == atTheSwitch).Select(join => join.A == atTheSwitch ? join.B.Track : join.A.Track));
    }
}
