using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class SignalFacingTests
{
    [Fact]
    public void A_signal_stands_where_its_tracks_meet_and_faces_along_the_track_it_lets_trains_into()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a", metres: 50).Track("b").Line("a", "b")
            .Signal("s", SignalKind.Block, guarded: "a", observed: "b")
            .Build();

        SignalFacing facing = layout.FacingOf(Assert.Single(layout.Signals))!;

        Assert.Equal((50, 0), (facing.At.X, facing.At.Y));
        Assert.Equal((1, 0), (facing.Towards.X, facing.Towards.Y));
    }

    [Fact]
    public void A_signal_facing_the_other_way_points_back_along_the_track()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a", metres: 50).Track("b").Line("a", "b")
            .Signal("s", SignalKind.Block, guarded: "b", observed: "a")
            .Build();

        SignalFacing facing = layout.FacingOf(Assert.Single(layout.Signals))!;

        Assert.Equal((50, 0), (facing.At.X, facing.At.Y));
        Assert.Equal((-1, 0), (facing.Towards.X, facing.Towards.Y));
    }
}
