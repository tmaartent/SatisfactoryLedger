using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class TrainErrorTests
{
    [Fact]
    public void A_stop_on_another_rail_network_has_no_path_from_the_stop_before_it()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("loop").Line("a", "loop").Join("loop", 1, "a", 0)
            .Track("elsewhere")
            .Station("Copper Hill", "a").Station("Coal Mine", "elsewhere")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        TrainRisk risk = Assert.Single(Of(layout, TrainRiskKind.NoPath), risk => risk.To?.Name == "Coal Mine");

        Assert.Equal(
            ("Copper Hill", TrainRiskSite.Station, "Coal Mine", new PointInMetres(200, 0, 0)),
            (risk.From?.Name, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["Coal Express"], risk.Trains.Select(train => train.Id));
        Assert.Equal(["elsewhere"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void A_one_headed_train_sent_to_a_dead_end_station_has_no_path_out_of_it()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("b").Line("a", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        TrainRisk risk = Assert.Single(Of(layout, TrainRiskKind.NoPath));

        Assert.Equal(("Coal Mine", "Copper Hill"), (risk.From?.Name, risk.To?.Name));
    }

    [Fact]
    public void A_train_on_a_loop_through_both_stations_has_a_path_to_each()
    {
        Assert.Empty(TrainRisks.Find(Loop()).Risks);
    }

    [Fact]
    public void A_stop_reachable_only_past_a_signal_from_behind_is_unreachable_with_signals()
    {
        RailLayout layout = Loop(builder => builder.Signal("turned round", SignalKind.Block, "b", "east"));

        TrainRisk risk = Assert.Single(Of(layout, TrainRiskKind.StationUnreachableWithSignals));

        Assert.Equal(
            ("Copper Hill", "Coal Mine", TrainRiskSite.Station, "Coal Mine"),
            (risk.From?.Name, risk.To?.Name, risk.Site, risk.SitsAt.Id));
        Assert.Empty(Of(layout, TrainRiskKind.NoPath));
    }

    [Fact]
    public void A_stop_twice_in_a_row_is_reached_by_driving_round_the_loop()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west")
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Empty(TrainRisks.Find(layout).Risks);
    }

    [Fact]
    public void A_signal_passed_from_the_front_keeps_the_stop_reachable()
    {
        RailLayout layout = Loop(builder => builder.Signal("facing on", SignalKind.Block, "east", "b"));

        Assert.Empty(TrainRisks.Find(layout).Risks);
    }

    [Fact]
    public void A_leg_with_two_equal_routes_is_left_unchecked_even_when_signals_turn_both_away()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("ahead").Track("behind", metres: 100.5).Track("b")
            .Join("a", 1, "ahead", 0).Join("ahead", 1, "b", 0)
            .Join("a", 0, "behind", 1).Join("behind", 0, "b", 0)
            .Signal("turned round ahead", SignalKind.Block, "b", "ahead")
            .Signal("turned round behind", SignalKind.Block, "b", "behind")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F <L", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Contains(layout.RouteOf(Assert.Single(layout.Trains)).Unpredictable, leg => leg.To?.Name == "Coal Mine" && leg.Why == LegProblem.EqualRoutes);
        Assert.Empty(Of(layout, TrainRiskKind.StationUnreachableWithSignals));
    }

    [Theory]
    [InlineData("F L>")]
    [InlineData("<L F")]
    [InlineData("F L> F")]
    [InlineData("F F")]
    public void A_train_with_no_locomotive_facing_away_from_it_at_either_end_has_an_invalid_locomotive_placement(string cars)
    {
        TrainRisk risk = Assert.Single(TrainRisks.Find(Loop(cars: cars)).Risks);

        Assert.Equal(
            (TrainRiskKind.InvalidLocomotivePlacement, TrainRiskSite.Train, "Coal Express", (string?)null, (PointInMetres?)null),
            (risk.Kind, risk.Site, risk.SitsAt.Id, risk.From?.Name, risk.Place));
    }

    [Theory]
    [InlineData("L> F")]
    [InlineData("F <L")]
    [InlineData("L> F <L")]
    public void A_locomotive_at_either_end_facing_away_from_the_train_can_drive_it(string cars)
    {
        Assert.Empty(TrainRisks.Find(Loop(cars: cars)).Risks);
    }

    private static RailLayout Loop(Action<RailLayoutBuilder>? build = null, string cars = "L> F")
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west")
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", cars, "Copper Hill", "Coal Mine");
        build?.Invoke(builder);
        return builder.Build();
    }

    private static IEnumerable<TrainRisk> Of(RailLayout layout, TrainRiskKind kind) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == kind);
}
