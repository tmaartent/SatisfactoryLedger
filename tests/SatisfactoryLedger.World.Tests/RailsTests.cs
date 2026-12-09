using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.SaveFile;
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

    [Fact]
    public void Tracks_joined_without_a_signal_between_them_are_in_the_same_block()
    {
        RailsResponse rails = SnapshotRails.For(Document);

        Assert.All(rails.Tracks, track => Assert.Equal(0, track.Block));
        Assert.All(rails.Tracks, track => Assert.False(track.PathBlock));
    }

    [Fact]
    public void Each_track_is_answered_with_its_block()
    {
        RailsResponse rails = SnapshotRails.For(WithSignal(SignalKind.Block));

        Assert.Equal([("approach", 0), ("beyond", 1)], rails.Tracks.Select(track => (track.Id, track.Block)).Order());
    }

    [Fact]
    public void Tracks_of_blocks_that_meet_are_answered_in_different_colours()
    {
        RailsResponse rails = SnapshotRails.For(WithSignal(SignalKind.Block));

        Assert.Equal([("approach", 0), ("beyond", 1)], rails.Tracks.Select(track => (track.Id, track.BlockColour)).Order());
    }

    [Fact]
    public void A_track_in_a_block_a_path_signal_leads_into_is_answered_as_in_a_path_block()
    {
        RailsResponse rails = SnapshotRails.For(WithSignal(SignalKind.Path));

        Assert.Equal([("approach", false), ("beyond", true)], rails.Tracks.Select(track => (track.Id, track.PathBlock)).Order());
    }

    [Fact]
    public void A_signal_is_answered_with_its_kind_where_it_stands_and_the_way_it_faces()
    {
        SignalResponse signal = Assert.Single(SnapshotRails.For(WithSignal(SignalKind.Path, twoWay: true)).Signals);

        Assert.Equal(("signal", SignalKind.Path, true), (signal.Id, signal.Kind, signal.TwoWay));
        Assert.Equal((50, 0), (signal.At.X, signal.At.Y));
        Assert.Equal((1, 0), (signal.Towards.X, signal.Towards.Y));
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_answers_no_signals()
    {
        Assert.Empty(SnapshotRails.For(Document with { Rails = null }).Signals);
    }

    private static SnapshotDocument WithSignal(SignalKind kind, bool twoWay = false)
    {
        static SavedTrack Straight(string id, double fromMetres, double toMetres)
        {
            SavedPosition along = new((toMetres - fromMetres) * 100, 0, 0);
            return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, 0, 0), along, along)]);
        }

        TrackEnd approach = new(BuildableId.Of("approach"), 1);
        TrackEnd beyond = new(BuildableId.Of("beyond"), 0);
        SavedRails rails = new([Straight("approach", 0, 50), Straight("beyond", 50, 150)], [new TrackJoin(approach, beyond)])
        {
            Signals = [new Signal(BuildableId.Of("signal"), kind, [approach], [beyond], twoWay)],
        };
        return SnapshotDocument.FromJson((Document with { Rails = RailsDocument.From(rails) }).ToJson());
    }
}
