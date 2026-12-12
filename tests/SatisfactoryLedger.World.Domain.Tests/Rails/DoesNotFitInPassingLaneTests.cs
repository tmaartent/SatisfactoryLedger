using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class DoesNotFitInPassingLaneTests
{
    [Fact]
    public void A_64_m_train_is_too_long_for_a_40_m_passing_lane()
    {
        TrainRisk risk = Assert.Single(Of(PassingLane(metres: 40)));

        Assert.Equal(
            ("Copper Hill", "Coal Mine", TrainRiskSite.Signal, "into the lane", new PointInMetres(200, 0, 0)),
            (risk.From?.Name, risk.To?.Name, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["Coal Express"], risk.Trains.Select(train => train.Id));
        Assert.Equal(
            [new DesignRiskNumber("train length", Metres: 64), new DesignRiskNumber("room", Metres: 40)],
            risk.Numbers.Select(number => number with { Metres = Math.Round(number.Metres!.Value, 1) }));
        Assert.Equal(["lane"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void A_64_m_train_fits_in_a_100_m_passing_lane()
    {
        Assert.Empty(Of(PassingLane(metres: 100)));
    }

    [Fact]
    public void A_train_as_long_as_its_passing_lane_fits_though_the_lane_measures_a_hair_short()
    {
        Assert.Empty(Of(PassingLane(metres: 63.5)));
    }

    [Fact]
    public void Two_tracks_side_by_side_on_one_way_track_are_not_a_passing_lane()
    {
        RailLayout layout = PassingLane(metres: 40, build: builder => builder.Signal("one way", SignalKind.Block, "a", "west"));

        Assert.Empty(Of(layout));
    }

    [Fact]
    public void A_branch_that_leaves_for_other_track_is_not_a_passing_lane()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("west").Track("lane", 40).Track("east").Track("b").Track("back").Track("elsewhere", 60)
            .Line("a", "west", "lane", "east", "b", "back").Join("back", 1, "a", 0)
            .Join("west", 1, "elsewhere", 0)
            .Signal("into the lane", SignalKind.Block, "west", "lane")
            .Signal("out of the lane", SignalKind.Block, "lane", "east")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F F F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Empty(Of(layout));
    }

    [Fact]
    public void The_stopped_train_stands_in_the_lane_and_its_tail_back_past_the_switch()
    {
        RailLayout layout = PassingLane(metres: 40);
        Train train = layout.Trains.Single();

        TrainStanding standing = Assert.Single(PassingLaneRoom.Of(layout, train, layout.RouteOf(train)));

        Assert.Equal(("into the lane", 40.0), (standing.Signal.Id.Id, Math.Round(standing.RoomMetres, 1)));
        Assert.Equal([("lane", 0.0, 40.0)], Rounded(standing.Stands));
        Assert.Equal([("west", 76.0, 100.0)], Rounded(standing.Tail));
    }

    [Fact]
    public void A_train_that_fits_stands_at_the_lanes_far_end_with_no_tail()
    {
        RailLayout layout = PassingLane(metres: 100);
        Train train = layout.Trains.Single();

        TrainStanding standing = Assert.Single(PassingLaneRoom.Of(layout, train, layout.RouteOf(train)));

        Assert.Equal([("lane", 36.0, 100.0)], Rounded(standing.Stands));
        Assert.Empty(standing.Tail);
    }

    [Fact]
    public void Trains_that_do_not_fit_in_one_passing_lane_are_one_risk_with_the_longest_train_first()
    {
        RailLayout layout = PassingLane(metres: 40, build: builder => builder.Train("Long Express", "L> F F F F", "Copper Hill", "Coal Mine"));

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal(["Long Express", "Coal Express"], risk.Trains.Select(train => train.Id));
        Assert.Equal(80, risk.Numbers.Single(number => number.Name == "train length").Metres);
    }

    private static List<(string, double, double)> Rounded(IEnumerable<TrackSpan> spans) =>
        [.. spans.Select(span => (span.Track.Id, Math.Round(span.FromMetres, 1), Math.Round(span.ToMetres, 1)))];

    private static RailLayout PassingLane(double metres, Action<RailLayoutBuilder>? build = null)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("west").Track("lane", metres).Track("east").Track("b").Track("back").Track("other side", metres + 20)
            .Line("a", "west", "lane", "east", "b", "back").Join("back", 1, "a", 0)
            .Join("west", 1, "other side", 0).Join("other side", 1, "east", 0)
            .Signal("into the lane", SignalKind.Block, "west", "lane")
            .Signal("out of the lane", SignalKind.Block, "lane", "east")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F F F", "Copper Hill", "Coal Mine");
        build?.Invoke(builder);
        return builder.Build();
    }

    private static IEnumerable<TrainRisk> Of(RailLayout layout) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == TrainRiskKind.DoesNotFitInPassingLane);
}
