using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class RouteTests
{
    private static Route RouteOf(RailLayout layout) => layout.RouteOf(Assert.Single(layout.Trains));

    private static string[] Tracks(Leg leg) => [.. leg.Tracks.Select(track => track.Id.Id)];

    [Fact]
    public void A_train_s_route_is_found_once_per_layout()
    {
        RailLayout layout = TwoWaysToCoalMine(signalAgainstTheShortWay: false);
        Train train = Assert.Single(layout.Trains);

        Assert.Same(layout.RouteOf(train), layout.RouteOf(train));
    }

    [Fact]
    public void A_leg_never_passes_a_one_way_signal_from_behind_when_a_longer_way_is_open()
    {
        RailLayout layout = TwoWaysToCoalMine(signalAgainstTheShortWay: true);

        Assert.Equal(["a", "long", "b"], Tracks(RouteOf(layout).Legs[0]));
    }

    [Fact]
    public void A_leg_passes_a_signal_from_behind_only_when_no_other_way_is_open()
    {
        RailLayout layout = TwoWaysToCoalMine(signalAgainstTheShortWay: true, build: builder => builder
            .Signal("against the long way", SignalKind.Block, "b", "long"));

        Assert.Equal(["a", "short", "b"], Tracks(RouteOf(layout).Legs[0]));
    }

    [Fact]
    public void A_leg_runs_the_shortest_way_from_one_stop_to_the_next()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("long", metres: 300).Track("short", metres: 100).Track("b")
            .Join("a", 1, "long", 0).Join("a", 1, "short", 0)
            .Join("b", 0, "long", 1).Join("b", 0, "short", 1)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Leg leg = RouteOf(layout).Legs[0];

        Assert.Equal(("Copper Hill", "Coal Mine"), (leg.From.Name, leg.To.Name));
        Assert.Equal(["a", "short", "b"], Tracks(leg));
    }

    [Fact]
    public void A_leg_is_as_long_as_its_tracks_without_the_100_m_a_train_station_passed_adds()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a", metres: 16).Track("past the station", metres: 250.5).Track("b", metres: 20)
            .Line("a", "past the station", "b")
            .Station("Copper Hill", "a").Station("Halfway", "past the station").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(286.5, RouteOf(layout).Legs[0].LengthMetres, precision: 6);
    }

    [Fact]
    public void Each_train_station_passed_adds_100_m_to_a_way()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("past the station", metres: 100).Track("round it", metres: 180).Track("b")
            .Join("a", 1, "past the station", 0).Join("a", 1, "round it", 0)
            .Join("b", 0, "past the station", 1).Join("b", 0, "round it", 1)
            .Station("Copper Hill", "a").Station("Coal Mine", "b").Station("Halfway", "past the station")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(["a", "round it", "b"], Tracks(RouteOf(layout).Legs[0]));
    }

    [Fact]
    public void Of_two_ways_within_1_m_the_one_of_fewer_tracks_is_taken()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("first half", metres: 100).Track("second half", metres: 100).Track("in one", metres: 200.6).Track("b")
            .Join("a", 1, "first half", 0).Join("a", 1, "in one", 0)
            .Line("first half", "second half")
            .Join("b", 0, "second half", 1).Join("b", 0, "in one", 1)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(["a", "in one", "b"], Tracks(RouteOf(layout).Legs[0]));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(100.8)]
    public void Two_ways_within_1_m_over_as_many_tracks_make_the_leg_unpredictable(double outerMetres)
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("outer", outerMetres).Track("inner").Track("b")
            .Join("a", 1, "outer", 0).Join("a", 1, "inner", 0)
            .Join("b", 0, "inner", 1).Join("b", 0, "outer", 1)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Route route = RouteOf(layout);

        UnpredictableLeg leg = route.Unpredictable[0];
        Assert.Equal(("Copper Hill", "Coal Mine", LegProblem.EqualRoutes), (leg.From?.Name, leg.To?.Name, leg.Why));
        Assert.Empty(route.Legs);
    }

    [Fact]
    public void The_last_stop_leads_back_to_the_first()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west")
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Route route = RouteOf(layout);

        Assert.Equal([["a", "east", "b"], ["b", "west", "a"]], route.Legs.Select(Tracks));
        Assert.Empty(route.Unpredictable);
    }

    [Fact]
    public void A_two_headed_train_drives_from_the_end_with_the_shorter_route()
    {
        Assert.Equal(["a", "behind", "b"], Tracks(RouteOf(EitherWay("L> F <L", behind: 50)).Legs[0]));
    }

    [Fact]
    public void A_train_with_one_locomotive_cannot_turn_round_to_the_shorter_route()
    {
        Assert.Equal(["a", "ahead", "b"], Tracks(RouteOf(EitherWay("L> F", behind: 50)).Legs[0]));
    }

    [Fact]
    public void A_tie_the_tie_breaks_do_not_settle_makes_the_leg_unpredictable()
    {
        Route route = RouteOf(EitherWay("L> F <L", behind: 100.5));

        UnpredictableLeg leg = route.Unpredictable[0];
        Assert.Equal(("Copper Hill", "Coal Mine", LegProblem.EqualRoutes), (leg.From?.Name, leg.To?.Name, leg.Why));
        Assert.DoesNotContain(route.Legs, predicted => predicted.From.Name == "Copper Hill");
    }

    [Fact]
    public void A_leg_with_no_way_to_its_next_stop_is_named()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("b").Line("a", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        UnpredictableLeg leg = Assert.Single(RouteOf(layout).Unpredictable);
        Assert.Equal(("Coal Mine", "Copper Hill", LegProblem.NoWay), (leg.From?.Name, leg.To?.Name, leg.Why));
    }

    [Fact]
    public void A_two_stop_timetable_with_one_train_station_no_longer_built_names_both_legs_unpredictable()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a")
            .Station("Copper Hill", "a")
            .Train("Coal Express", "L> F", "Copper Hill", "Dismantled")
            .Build();
        Train train = Assert.Single(layout.Trains);

        Assert.Equal(2, layout.TimetableOf(train).Count);
        Assert.Equal(
            [("Copper Hill", null, LegProblem.NoTrainStation), (null, "Copper Hill", LegProblem.NoTrainStation)],
            layout.RouteOf(train).Unpredictable.Select(leg => (leg.From?.Name, leg.To?.Name, leg.Why)));
    }

    [Fact]
    public void A_leg_to_or_from_a_train_station_no_longer_built_is_named()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west")
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Dismantled", "Coal Mine")
            .Build();

        Route route = RouteOf(layout);

        Assert.Equal(
            [("Copper Hill", null, LegProblem.NoTrainStation), (null, "Coal Mine", LegProblem.NoTrainStation)],
            route.Unpredictable.Select(leg => (leg.From?.Name, leg.To?.Name, leg.Why)));
        Assert.Equal([["b", "west", "a"]], route.Legs.Select(Tracks));
    }

    [Fact]
    public void A_train_goes_from_the_single_side_of_a_switch_to_a_branch_never_from_one_branch_to_the_other()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("trunk").Track("b")
            .Join("a", 1, "trunk", 0).Join("b", 0, "trunk", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(LegProblem.NoWay, RouteOf(layout).Unpredictable[0].Why);
    }

    [Fact]
    public void A_leg_passes_its_blocks_in_order()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("east").Track("further east").Track("b")
            .Line("a", "east", "further east", "b")
            .Signal("into the east", SignalKind.Block, guarded: "a", observed: "east")
            .Signal("into the station", SignalKind.Block, guarded: "further east", observed: "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(
            [["a"], ["east", "further east"], ["b"]],
            RouteOf(layout).Legs[0].Blocks.Select(block => block.Tracks.Select(track => track.Id.Id)));
    }

    [Fact]
    public void A_train_with_fewer_than_two_stops_has_no_route()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Station("Copper Hill", "a")
            .Train("Coal Express", "L> F", "Copper Hill")
            .Build();

        Assert.Equal((0, 0), (RouteOf(layout).Legs.Count, RouteOf(layout).Unpredictable.Count));
    }

    [Fact]
    public void A_turning_loop_driven_either_way_round_is_no_tie_since_both_ways_hold_the_same_tracks()
    {
        RailLayout layout = new RailLayoutBuilder().Track("west").Track("east").Line("west", "east")
            .Track("west loop out").Track("west loop back")
            .Join("west", 0, "west loop out", 0).Line("west loop out", "west loop back").Join("west loop back", 1, "west", 0)
            .Track("east loop out").Track("east loop back")
            .Join("east", 1, "east loop out", 0).Line("east loop out", "east loop back").Join("east loop back", 1, "east", 1)
            .Station("Copper Hill", "west").Station("Coal Mine", "east")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Route route = RouteOf(layout);

        Assert.Equal((2, 0), (route.Legs.Count, route.Unpredictable.Count));
    }

    [Fact]
    public void A_leg_that_signals_keep_the_train_from_says_so_and_keeps_the_way_it_would_take_without_them()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west")
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Signal("turned round", SignalKind.Block, "b", "east")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(
            [("Coal Mine", LegProblem.StationUnreachableWithSignals), ("Copper Hill", null)],
            RouteOf(layout).Legs.Select(leg => (leg.To.Name, leg.Problem)));
        Assert.Equal(["a", "east", "b"], Tracks(RouteOf(layout).Legs[0]));
    }

    [Fact]
    public void A_train_that_cannot_drive_itself_has_no_route_and_says_so_of_each_leg()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west")
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "F L>", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Empty(RouteOf(layout).Legs);
        Assert.Equal(
            [("Copper Hill", "Coal Mine", LegProblem.InvalidLocomotivePlacement), ("Coal Mine", "Copper Hill", LegProblem.InvalidLocomotivePlacement)],
            RouteOf(layout).Unpredictable.Select(leg => (leg.From?.Name, leg.To?.Name, leg.Why)));
    }

    private static RailLayout TwoWaysToCoalMine(bool signalAgainstTheShortWay, Action<RailLayoutBuilder>? build = null)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("short", metres: 100).Track("long", metres: 300).Track("b").Track("back")
            .Join("a", 1, "short", 0).Join("short", 1, "b", 0)
            .Join("a", 1, "long", 0).Join("long", 1, "b", 0)
            .Join("b", 1, "back", 0).Join("back", 1, "a", 0)
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine");
        if (signalAgainstTheShortWay)
        {
            builder.Signal("against the short way", SignalKind.Block, "b", "short");
        }

        build?.Invoke(builder);
        return builder.Build();
    }

    private static RailLayout EitherWay(string cars, double behind) => new RailLayoutBuilder()
        .Track("a").Track("ahead", metres: 100).Track("behind", metres: behind).Track("b")
        .Join("a", 1, "ahead", 0).Join("ahead", 1, "b", 0)
        .Join("a", 0, "behind", 1).Join("behind", 0, "b", 0)
        .Station("Copper Hill", "a").Station("Coal Mine", "b")
        .Train("Coal Express", cars, "Copper Hill", "Coal Mine")
        .Build();
}
