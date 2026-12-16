using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class DoesNotFitAfterPathSignalTests
{
    private const string LongTrain = "L> F F F";

    [Fact]
    public void A_64_m_train_is_too_long_for_a_40_m_block_after_the_path_block()
    {
        TrainRisk risk = Assert.Single(Of(Junction(after: 40)));

        Assert.Equal(
            ("Copper Hill", "Coal Mine", TrainRiskSite.Signal, "out of junction", new PointInMetres(120, 0, 0)),
            (risk.From?.Name, risk.To?.Name, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["Coal Express"], risk.Trains.Select(train => train.Id));
        Assert.Equal(
            [new DesignRiskNumber("train length", Metres: 64), new DesignRiskNumber("room", Metres: 40)],
            risk.Numbers.Select(number => number with { Metres = Math.Round(number.Metres!.Value, 1) }));
        Assert.Equal(["after"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void A_64_m_train_fits_in_a_100_m_block_after_the_path_block()
    {
        Assert.Empty(Of(Junction(after: 100)));
    }

    [Fact]
    public void The_room_ends_at_the_trains_own_stop_when_it_docks_inside_that_block_where_it_stands_with_nothing_ahead()
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("b", 40).Track("beyond").Track("west")
            .Line("a", "junction", "b", "beyond", "west").Join("west", 1, "a", 0)
            .Signal("into junction", SignalKind.Path, "a", "junction")
            .Signal("out of junction", SignalKind.Block, "junction", "b")
            .Signal("on", SignalKind.Block, "beyond", "west")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine");
        RailLayout layout = WithATrainCrossingTheJunction(builder).Build();

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal(40, risk.Numbers.Single(number => number.Name == "room").Metres!.Value, 1);
    }

    [Fact]
    public void A_train_as_long_as_its_room_fits_though_the_room_measures_a_hair_short()
    {
        RailLayout layout = Junction(after: 63.5);

        Assert.Empty(Of(layout));
    }

    [Fact]
    public void Trains_that_do_not_fit_after_one_signal_are_one_risk_with_the_longest_train_first()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Long Express", "L> F F F F", "Copper Hill", "Coal Mine"));

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal(["Long Express", "Coal Express"], risk.Trains.Select(train => train.Id));
        Assert.Equal(("Copper Hill", "Coal Mine"), (risk.From?.Name, risk.To?.Name));
        Assert.Equal(
            [new DesignRiskNumber("train length", Metres: 80), new DesignRiskNumber("room", Metres: 40)],
            risk.Numbers.Select(number => number with { Metres = Math.Round(number.Metres!.Value, 1) }));
    }

    [Fact]
    public void Trains_held_at_one_signal_on_different_legs_name_no_leg()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Iron Run", LongTrain, "West Yard", "Coal Mine"));

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal(["Coal Express", "Iron Run"], risk.Trains.Select(train => train.Id));
        Assert.Equal((null, null), (risk.From, risk.To));
    }

    [Fact]
    public void A_risk_carries_where_its_longest_train_stands_on_the_first_such_leg_of_its_timetable()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Loop Freight", "L> F F F F", "West Yard", "Coal Mine", "Copper Hill", "Coal Mine"));

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal((null, null), (risk.From, risk.To));
        Assert.Equal(("West Yard", "Coal Mine"), (risk.Standing?.From.Name, risk.Standing?.To.Name));
        Assert.Equal([("after", 0.0, 40.0)], Rounded(risk.Standing!.Stands));
        Assert.Equal(5, risk.Standing.Vehicles.Count);
    }

    [Fact]
    public void Two_risks_at_one_signal_with_different_rooms_each_carry_their_own_standing()
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("after", 40).Track("b").Track("west").Track("short", 30).Track("short back")
            .Line("a", "junction", "after", "b", "west").Join("west", 1, "a", 0)
            .Join("junction", 1, "short", 0).Line("short", "short back").Join("short back", 1, "west", 0)
            .Signal("into junction", SignalKind.Path, "a", "junction")
            .Signal("out of junction", SignalKind.Block, [new TrackEnd(BuildableId.Of("junction"), 1)], [new TrackEnd(BuildableId.Of("after"), 0), new TrackEnd(BuildableId.Of("short"), 0)])
            .Signal("on", SignalKind.Block, "after", "b")
            .Signal("off the short track", SignalKind.Block, "short", "short back")
            .Station("Copper Hill", "a").Station("Coal Mine", "b").Station("Short Yard", "short back")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine")
            .Train("Short Freight", LongTrain, "Copper Hill", "Short Yard")
            .Train("Shuttle", "L>", "Copper Hill", "Coal Mine")
            .Train("Short Shuttle", "L>", "Copper Hill", "Short Yard");
        RailLayout layout = WithATrainCrossingTheJunction(builder).Build();

        List<TrainRisk> risks = [.. Of(layout)];

        Assert.Equal(
            [("Coal Express", "after", "after"), ("Short Freight", "short", "short")],
            risks
                .Select(risk => (risk.Trains.Single().Id, risk.Standing!.Room.Single().Id.Id, risk.Standing.Stands.Single().Track.Id))
                .OrderBy(risk => risk.Item1));
        Assert.All(risks, risk => Assert.Equal("out of junction", risk.SitsAt.Id));
    }

    [Fact]
    public void A_tail_no_other_train_crosses_holds_nobody_up()
    {
        Assert.Empty(Of(Junction(after: 40, crossed: false)));
    }

    [Fact]
    public void A_train_that_follows_into_the_same_room_is_held_up_by_the_full_room_not_by_the_tail()
    {
        RailLayout layout = Junction(after: 40, crossed: false, build: builder => builder.Train("Follower", "L>", "West Yard", "Coal Mine"));

        Assert.Empty(Of(layout));
    }

    [Fact]
    public void A_train_nothing_can_hold_up_ahead_of_the_room_never_stops_in_it()
    {
        Assert.Empty(Of(Junction(after: 40, heldAhead: false)));
    }

    [Fact]
    public void A_train_on_another_way_through_the_junction_that_runs_over_the_tails_track_is_held_up_by_it()
    {
        RailLayout layout = Junction(after: 40, crossed: false, build: builder => builder
            .Track("branch").Track("branch back")
            .Join("junction", 1, "branch", 0).Line("branch", "branch back").Join("branch back", 1, "west", 0)
            .Signal("into the branch", SignalKind.Block, "junction", "branch")
            .Station("Branch Yard", "branch back")
            .Train("Branch Express", "L>", "Copper Hill", "Branch Yard"));

        Assert.Single(Of(layout));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void A_train_onto_another_branch_of_the_switch_the_tail_stands_on_is_held_up_by_it(bool spurTrain, int risks)
    {
        RailLayout layout = Junction(after: 40, crossed: false, spur: true, build: builder =>
        {
            if (spurTrain)
            {
                builder.Train("Spur Express", "L>", "Copper Hill", "Spur Yard");
            }
        });

        Assert.Equal(risks, Of(layout).Count());
    }

    [Fact]
    public void A_branch_the_long_train_takes_only_on_another_leg_is_still_another_branch_where_its_tail_stands()
    {
        RailLayout layout = Junction(after: 40, crossed: false, spur: true, build: builder => builder
            .Train("Spur Express", "L>", "Copper Hill", "Spur Yard")
            .Train("Spur Freight", LongTrain, "Copper Hill", "Coal Mine", "Spur Yard"));

        Assert.Contains("Spur Freight", Of(layout).SelectMany(risk => risk.Trains).Select(train => train.Id));
    }

    [Fact]
    public void Only_trains_whose_routes_pass_the_signal_are_checked_there()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder
            .Track("c").Track("d").Line("c", "d").Join("d", 1, "c", 0)
            .Station("Iron Mine", "c").Station("Iron Works", "d")
            .Train("Iron Express", LongTrain, "Iron Mine", "Iron Works"));

        Assert.Equal(["Coal Express"], Of(layout).SelectMany(risk => risk.Trains).Select(train => train.Id));
    }

    [Fact]
    public void A_block_signal_after_a_block_that_is_no_path_block_is_not_checked()
    {
        RailLayout layout = Junction(after: 40, into: SignalKind.Block);

        Assert.Empty(Of(layout));
    }

    [Fact]
    public void The_stopped_train_stands_in_the_room_and_its_tail_in_the_path_block()
    {
        TrainStanding? standing = Assert.Single(Of(Junction(after: 40))).Standing;

        Assert.Equal("out of junction", standing?.Signal.Id.Id);
        Assert.Equal([("after", 0.0, 40.0)], Rounded(standing!.Stands));
        Assert.Equal([("junction", 0.0, 20.0), ("a", 96.0, 100.0)], Rounded(standing.Tail));
    }

    [Fact]
    public void Each_span_runs_from_the_rear_to_the_front_the_way_the_train_travels()
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("after", 40).Track("b").Track("west")
            .Line("a", "junction").Join("junction", 1, "after", 1).Join("after", 0, "b", 0).Line("b", "west").Join("west", 1, "a", 0)
            .Signal("into junction", SignalKind.Path, "a", "junction")
            .Signal("out of junction", SignalKind.Block, "junction", "after")
            .Signal("on", SignalKind.Block, "after", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine")
            .Train("Shuttle", "L>", "Copper Hill", "Coal Mine");
        RailLayout layout = WithATrainCrossingTheJunction(builder).Build();

        TrainStanding standing = Assert.Single(Of(layout)).Standing!;

        Assert.Equal([("after", 40.0, 0.0)], Rounded(standing.Stands));
        Assert.Equal([("junction", 0.0, 20.0), ("a", 96.0, 100.0)], Rounded(standing.Tail));
    }

    [Fact]
    public void A_train_driven_from_a_locomotive_at_its_back_stands_with_that_locomotive_first()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Reversed", "F F F F <L", "Copper Hill", "Coal Mine"));

        TrainStanding standing = Assert.Single(Of(layout)).Standing!;

        Assert.Equal(
            [VehicleKind.Locomotive, VehicleKind.FreightWagon, VehicleKind.FreightWagon, VehicleKind.FreightWagon, VehicleKind.FreightWagon],
            standing.Vehicles.Select(vehicle => vehicle.Kind));
    }

    [Fact]
    public void A_train_that_cannot_drive_itself_stands_after_no_path_block()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Backwards", "<L F F F F", "Copper Hill", "Coal Mine"));

        Assert.DoesNotContain("Backwards", Of(layout).SelectMany(risk => risk.Trains).Select(train => train.Id));
    }

    private static RailLayout Junction(
        double after,
        SignalKind into = SignalKind.Path,
        Action<RailLayoutBuilder>? build = null,
        bool heldAhead = true,
        bool crossed = true,
        bool spur = false)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("after", after).Track("b").Track("west")
            .Line("a", "junction", "after", "b", "west").Join("west", 1, "a", 0)
            .Signal("out of junction", SignalKind.Block, "junction", "after")
            .Signal("on", SignalKind.Block, "after", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b").Station("West Yard", "west")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine");
        if (spur)
        {
            builder.Track("spur").Track("spur back")
                .Join("a", 1, "spur", 0).Line("spur", "spur back").Join("spur back", 1, "west", 0)
                .Signal("into junction", into, [new TrackEnd(BuildableId.Of("a"), 1)], [new TrackEnd(BuildableId.Of("junction"), 0), new TrackEnd(BuildableId.Of("spur"), 0)])
                .Signal("off the spur", SignalKind.Block, "spur", "spur back")
                .Station("Spur Yard", "spur back");
        }
        else
        {
            builder.Signal("into junction", into, "a", "junction");
        }

        if (heldAhead)
        {
            builder.Train("Shuttle", "L>", "Copper Hill", "Coal Mine");
        }

        if (crossed)
        {
            WithATrainCrossingTheJunction(builder);
        }

        build?.Invoke(builder);
        return builder.Build();
    }

    private static RailLayoutBuilder WithATrainCrossingTheJunction(RailLayoutBuilder builder)
    {
        PointInMetres across = new(0, 100, 0);
        return builder
            .Track("x1").Track("crossing", new CurvePoint(new PointInMetres(110, -50, 0), across, across), new CurvePoint(new PointInMetres(110, 50, 0), across, across)).Track("x2")
            .Line("x1", "crossing", "x2").Join("x2", 1, "x1", 0)
            .Station("Quarry", "x1").Station("Smelter", "x2")
            .Train("Cross Express", "L> F", "Quarry", "Smelter");
    }

    private static IEnumerable<TrainRisk> Of(RailLayout layout) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == TrainRiskKind.DoesNotFitAfterPathSignal);

    private static List<(string, double, double)> Rounded(IEnumerable<TrackSpan> spans) =>
        [.. spans.Select(span => (span.Track.Id, Math.Round(span.FromMetres, 1), Math.Round(span.ToMetres, 1)))];
}
