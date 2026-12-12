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
    public void The_room_ends_at_the_trains_own_stop_when_it_docks_inside_that_block()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("b", 40).Track("beyond").Track("west")
            .Line("a", "junction", "b", "beyond", "west").Join("west", 1, "a", 0)
            .Signal("into junction", SignalKind.Path, "a", "junction")
            .Signal("out of junction", SignalKind.Block, "junction", "b")
            .Signal("on", SignalKind.Block, "beyond", "west")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine")
            .Build();

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal(40, risk.Numbers.Single(number => number.Name == "room").Metres!.Value, 1);
    }

    [Fact]
    public void A_train_as_long_as_its_room_fits_though_the_room_measures_a_hair_short()
    {
        RailLayout layout = Junction(after: 63.5);
        Train train = layout.Trains.Single();

        Assert.Empty(Of(layout));
        Assert.Empty(Assert.Single(PathSignalRoom.Of(layout, train, layout.RouteOf(train))).Tail);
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
        RailLayout layout = Junction(after: 40, build: builder => builder
            .Station("West Yard", "west")
            .Train("Iron Run", LongTrain, "West Yard", "Coal Mine"));

        TrainRisk risk = Assert.Single(Of(layout));

        Assert.Equal(["Coal Express", "Iron Run"], risk.Trains.Select(train => train.Id));
        Assert.Equal((null, null), (risk.From, risk.To));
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
        RailLayout layout = Junction(after: 40);
        Train train = layout.Trains.Single();

        TrainStanding standing = Assert.Single(PathSignalRoom.Of(layout, train, layout.RouteOf(train)));

        Assert.Equal("out of junction", standing.Signal.Id.Id);
        Assert.Equal([("after", 0.0, 40.0)], Rounded(standing.Stands));
        Assert.Equal([("junction", 0.0, 20.0), ("a", 96.0, 100.0)], Rounded(standing.Tail));
    }

    [Fact]
    public void Each_span_runs_from_the_rear_to_the_front_the_way_the_train_travels()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("after", 40).Track("b").Track("west")
            .Line("a", "junction").Join("junction", 1, "after", 1).Join("after", 0, "b", 0).Line("b", "west").Join("west", 1, "a", 0)
            .Signal("into junction", SignalKind.Path, "a", "junction")
            .Signal("out of junction", SignalKind.Block, "junction", "after")
            .Signal("on", SignalKind.Block, "after", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine")
            .Build();
        Train train = layout.Trains.Single();

        TrainStanding standing = Assert.Single(PathSignalRoom.Of(layout, train, layout.RouteOf(train)));

        Assert.Equal([("after", 40.0, 0.0)], Rounded(standing.Stands));
        Assert.Equal([("junction", 0.0, 20.0), ("a", 96.0, 100.0)], Rounded(standing.Tail));
    }

    [Fact]
    public void A_train_driven_from_a_locomotive_at_its_back_stands_with_that_locomotive_first()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Reversed", "F F <L", "Copper Hill", "Coal Mine"));
        Train train = layout.Trains.Single(train => train.Name == "Reversed");

        TrainStanding standing = Assert.Single(PathSignalRoom.Of(layout, train, layout.RouteOf(train)));

        Assert.Equal([VehicleKind.Locomotive, VehicleKind.FreightWagon, VehicleKind.FreightWagon], standing.Vehicles.Select(vehicle => vehicle.Kind));
    }

    [Fact]
    public void A_train_that_fits_stands_at_the_far_end_of_the_room_with_no_tail()
    {
        RailLayout layout = Junction(after: 100);
        Train train = layout.Trains.Single();

        TrainStanding standing = Assert.Single(PathSignalRoom.Of(layout, train, layout.RouteOf(train)));

        Assert.Equal([("after", 36.0, 100.0)], Rounded(standing.Stands));
        Assert.Empty(standing.Tail);
    }

    [Fact]
    public void A_train_that_cannot_drive_itself_stands_after_no_path_block()
    {
        RailLayout layout = Junction(after: 40, build: builder => builder.Train("Backwards", "<L F", "Copper Hill", "Coal Mine"));
        Train train = layout.Trains.Single(train => train.Name == "Backwards");

        Assert.Empty(PathSignalRoom.Of(layout, train, layout.RouteOf(train)));
    }

    private static RailLayout Junction(double after, SignalKind into = SignalKind.Path, Action<RailLayoutBuilder>? build = null)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("junction", 20).Track("after", after).Track("b").Track("west")
            .Line("a", "junction", "after", "b", "west").Join("west", 1, "a", 0)
            .Signal("into junction", into, "a", "junction")
            .Signal("out of junction", SignalKind.Block, "junction", "after")
            .Signal("on", SignalKind.Block, "after", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", LongTrain, "Copper Hill", "Coal Mine");
        build?.Invoke(builder);
        return builder.Build();
    }

    private static IEnumerable<TrainRisk> Of(RailLayout layout) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == TrainRiskKind.DoesNotFitAfterPathSignal);

    private static List<(string, double, double)> Rounded(IEnumerable<TrackSpan> spans) =>
        [.. spans.Select(span => (span.Track.Id, Math.Round(span.FromMetres, 1), Math.Round(span.ToMetres, 1)))];
}
