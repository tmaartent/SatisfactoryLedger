using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A32")]
public class NearestTrainStationTests
{
    [Fact]
    public void A_risk_that_sits_at_a_train_station_names_that_station_even_when_another_ones_middle_lies_closer()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("before", 10).Track("last").Line("before", "last")
            .Station("Just Before", "before").Station("Coal Mine", "last")
            .Build();

        RailDesignRisk risk = Assert.Single(
            RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.DeadEndStation && risk.SitsAt.Id == "Coal Mine");

        Assert.Equal(new NearestStation("Coal Mine", 0), risk.NearestStation);
    }

    [Fact]
    public void A_rail_design_risk_names_the_closest_train_station_on_its_network_in_a_straight_line_in_3D()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", 10)
            .Track("up", Straight(new PointInMetres(0, 30, 0), new PointInMetres(0, 30, 80)))
            .Track("far", Straight(new PointInMetres(0, 100, 0), new PointInMetres(0, 100, 20)))
            .Join("a", 1, "up", 0).Join("up", 1, "far", 0).BufferStop("stop", "far", 1)
            .Station("Up High", "up").Station("Far Away", "far")
            .Build();

        Assert.Equal(new NearestStation("Up High", 50), DeadEndOn("a", layout).NearestStation);
    }

    [Fact]
    public void A_train_station_on_another_rail_network_is_never_named_even_when_it_lies_closer()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", 10)
            .Track("own", Straight(new PointInMetres(0, 300, 0), new PointInMetres(0, 300, 20)))
            .Track("other", Straight(new PointInMetres(0, 5, 0), new PointInMetres(0, 5, 20)))
            .Join("a", 1, "own", 0).BufferStop("own stop", "own", 1)
            .BufferStop("other west", "other", 0).BufferStop("other east", "other", 1)
            .Station("Own", "own").Station("Other", "other")
            .Build();

        Assert.Equal("Own", DeadEndOn("a", layout).NearestStation?.Name);
    }

    [Fact]
    public void A_risk_on_a_rail_network_with_no_train_station_has_no_nearest_station()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a")
            .Track("other", Straight(new PointInMetres(0, 5, 0), new PointInMetres(0, 5, 20)))
            .BufferStop("west", "a", 0).BufferStop("other west", "other", 0).BufferStop("other east", "other", 1)
            .Station("Other", "other")
            .Build();

        Assert.Null(DeadEndOn("a", layout).NearestStation);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    public void Track_ends_not_joined_between_two_rail_networks_name_the_closest_train_station_on_either(string withTheStation)
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Station("Depot", withTheStation).Build();

        RailDesignRisk gap = Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.TrackEndsNotJoined);

        Assert.Equal(new NearestStation("Depot", 50), gap.NearestStation);
    }

    private static RailDesignRisk DeadEndOn(string track, RailLayout layout) =>
        Assert.Single(RailDesignRisks.Find(layout).Risks, risk => risk.Kind == RailDesignRiskKind.DeadEnd && risk.SitsAt.Id == track);

    private static CurvePoint[] Straight(PointInMetres from, PointInMetres to)
    {
        PointInMetres along = new(to.X - from.X, to.Y - from.Y, to.Z - from.Z);
        return [new CurvePoint(from, along, along), new CurvePoint(to, along, along)];
    }
}
