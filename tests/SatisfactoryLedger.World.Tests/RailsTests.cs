using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

namespace SatisfactoryLedger.World.Tests;

public class RailsTests
{
    private static readonly string StationTrack = Id("Build_RailroadTrackIntegrated_C_2147427751");

    [Fact]
    public void The_rails_answer_every_track_of_the_snapshot()
    {
        RailsResponse rails = SnapshotRails.For(Document);

        Assert.True(rails.HoldsRails);
        Assert.Equal(4, rails.Tracks.Count);
    }

    [Fact]
    public void A_track_s_curve_is_answered_in_metres()
    {
        TrackResponse track = SnapshotRails.For(Document).Tracks.Single(track => track.Id == StationTrack);

        Assert.Equal((2535, -1908), (Math.Round(track.Curve[0].Location.X), Math.Round(track.Curve[0].Location.Y)));
    }

    [Fact]
    public void A_track_is_answered_with_its_length()
    {
        TrackResponse track = SnapshotRails.For(Document).Tracks.Single(track => track.Id == StationTrack);

        Assert.Equal(16, track.LengthMetres, 1);
    }

    [Fact]
    public void Tracks_joined_to_each_other_are_on_the_same_rail_network()
    {
        Assert.All(SnapshotRails.For(Document).Tracks, track => Assert.Equal(0, track.RailNetwork));
    }

    [Fact]
    public void Each_train_station_on_its_own_is_a_rail_network_of_its_own()
    {
        RailsResponse rails = SnapshotRails.For(PipeTestWorld.Document);

        Assert.Equal([0, 0, 1, 1, 2, 2], rails.Tracks.Select(track => track.RailNetwork).Order());
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_answers_that_it_does_not_hold_the_rails()
    {
        RailsResponse rails = SnapshotRails.For(Document with { Rails = null });

        Assert.False(rails.HoldsRails);
        Assert.Empty(rails.Tracks);
    }
}
