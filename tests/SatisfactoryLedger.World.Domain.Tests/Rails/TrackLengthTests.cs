using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class TrackLengthTests
{
    private const double QuarterCircleTangent = 16.57;

    private static Track Only(RailLayout layout) => Assert.Single(layout.Tracks);

    [Fact]
    public void A_straight_track_is_as_long_as_from_one_end_to_the_other()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a", metres: 12).Build();

        Assert.Equal(12, Only(layout).LengthMetres, 3);
    }

    [Fact]
    public void A_bent_track_is_as_long_as_its_curve()
    {
        RailLayout layout = new RailLayoutBuilder().Track(
            "bend",
            new CurvePoint(new PointInMetres(0, 0, 0), new PointInMetres(QuarterCircleTangent, 0, 0), new PointInMetres(QuarterCircleTangent, 0, 0)),
            new CurvePoint(new PointInMetres(10, 10, 0), new PointInMetres(0, QuarterCircleTangent, 0), new PointInMetres(0, QuarterCircleTangent, 0)))
            .Build();

        Assert.Equal(5 * Math.PI, Only(layout).LengthMetres, 1);
    }

    [Fact]
    public void A_track_climbing_a_slope_is_as_long_as_the_slope()
    {
        PointInMetres along = new(30, 0, 40);
        RailLayout layout = new RailLayoutBuilder().Track(
            "ramp",
            new CurvePoint(new PointInMetres(0, 0, 0), along, along),
            new CurvePoint(new PointInMetres(30, 0, 40), along, along))
            .Build();

        Assert.Equal(50, Only(layout).LengthMetres, 3);
    }
}
