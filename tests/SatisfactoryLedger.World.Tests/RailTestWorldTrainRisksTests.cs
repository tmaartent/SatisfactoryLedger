using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;

using static SatisfactoryLedger.World.Tests.TestRails;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A27")]
public class RailTestWorldTrainRisksTests
{
    private const string T6Wrong = "T6 Wrong";
    private const string A9Wrong = "A9 Wrong";
    private const string A13Wrong = "A13 Wrong";
    private const string A13Right = "A13 Right";
    private const string A14Wrong = "A14 Wrong";
    private const string A15Wrong = "A15 Wrong";
    private const string T2Wrong = "T2 Wrong";
    private const string T2Right = "T2 Right";
    private const string T7 = "T7";
    private const string G3 = "G3";

    private static readonly Wire.RailsResult Rails = RailsOf(RailTestWorld.Document);

    private static readonly RailsResponse Answer = RailsResponse.From(Rails);

    private static readonly Wire.TrainRiskKind[] GameErrors = [Wire.TrainRiskKind.NoPath, Wire.TrainRiskKind.StationUnreachableWithSignals, Wire.TrainRiskKind.InvalidLocomotivePlacement];

    public static TheoryData<string, string> TrainsPerSign => new()
    {
        { "T1 Wrong", "one-headed 16m risks=[] unpredictable=[] legs=2 + one-headed 64m risks=[DoesNotFitAfterPathSignal:1,LongerThanItsPlatforms:2] unpredictable=[] legs=2" },
        { "T1 Right", "one-headed 16m risks=[] unpredictable=[] legs=2 + one-headed 16m risks=[] unpredictable=[] legs=2 + one-headed 16m risks=[] unpredictable=[] legs=2" },
        { T2Wrong, "two-headed 80m risks=[DoesNotFitInPassingLane:2,LongerThanItsPlatforms:2] unpredictable=[] legs=2 + two-headed 80m risks=[DoesNotFitInPassingLane:2,LongerThanItsPlatforms:2] unpredictable=[] legs=2" },
        { T2Right, "two-headed 80m risks=[LongerThanItsPlatforms:2] unpredictable=[] legs=2 + two-headed 80m risks=[LongerThanItsPlatforms:2] unpredictable=[] legs=2" },
        { A14Wrong, "one-headed 16m risks=[WaitCycle:3] unpredictable=[] legs=2 + one-headed 16m risks=[WaitCycle:3] unpredictable=[] legs=2" },
        { "A14 Right", "one-headed 16m risks=[] unpredictable=[] legs=2" },
        { "T4 Wrong", "one-headed 64m risks=[LongerThanItsPlatforms:2] unpredictable=[] legs=2" },
        { "T4 Right", "one-headed 64m risks=[] unpredictable=[] legs=2" },
        { "T5 Wrong", "two-headed 32m risks=[TrainStationOnAThroughLine:1] unpredictable=[] legs=2 + two-headed 32m risks=[TrainStationOnAThroughLine:1] unpredictable=[] legs=3" },
        { "T5 Right", "two-headed 32m risks=[] unpredictable=[] legs=2 + two-headed 32m risks=[] unpredictable=[] legs=3" },
        { T6Wrong, "one-headed 16m risks=[NoPath:1] unpredictable=[NoWay] legs=1 + one-headed 32m risks=[InvalidLocomotivePlacement:1] unpredictable=[InvalidLocomotivePlacement,InvalidLocomotivePlacement] legs=0" },
        { A9Wrong, "two-headed 32m risks=[StationUnreachableWithSignals:2] unpredictable=[] legs=2" },
        { A13Wrong, "one-headed 16m risks=[NoPath:1] unpredictable=[NoWay] legs=1" },
        { A13Right, "two-headed 32m risks=[] unpredictable=[] legs=2" },
        { T7, "one-headed 16m risks=[] unpredictable=[EqualRoutes] legs=1" },
        { G3, "one-headed 16m risks=[] unpredictable=[] legs=2" },
        { A15Wrong, "one-headed 16m risks=[WaitCycle:1] unpredictable=[] legs=2 + one-headed 16m risks=[WaitCycle:1] unpredictable=[] legs=2 + one-headed 16m risks=[WaitCycle:1] unpredictable=[] legs=2" },
        { "A15 Right", "one-headed 16m risks=[] unpredictable=[] legs=2 + one-headed 16m risks=[] unpredictable=[] legs=2" },
    };

    [Theory]
    [MemberData(nameof(TrainsPerSign))]
    public void An_item_s_trains_hit_exactly_the_rules_its_build_should(string sign, string expected)
    {
        Assert.Equal(expected, string.Join(" + ", TrainsOn(sign).Select(Describe).Order(StringComparer.Ordinal)));
    }

    [Theory]
    [InlineData(T6Wrong, "InvalidLocomotivePlacement,NoPath")]
    [InlineData(A9Wrong, "StationUnreachableWithSignals")]
    [InlineData(A13Wrong, "NoPath")]
    [InlineData(A13Right, "")]
    [InlineData(T7, "")]
    [InlineData(G3, "")]
    public void The_train_errors_on_an_item_are_the_ones_the_game_showed_the_owner(string sign, string shown)
    {
        string[] errors = TrainsOn(sign).SelectMany(RisksOf).Select(risk => risk.Kind).Where(kind => GameErrors.Contains(kind)).Distinct().Select(kind => kind.ToString()).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(shown, string.Join(",", errors));
    }

    [Theory]
    [InlineData(A14Wrong, 2)]
    [InlineData(A15Wrong, 3)]
    public void A_wait_cycle_names_the_blocks_and_trains_that_wait_on_each_other(string sign, int cycleSize)
    {
        TrainRiskResponse[] cycles = [.. TrainsOn(sign).SelectMany(RisksOf).Where(risk => risk.Kind == Wire.TrainRiskKind.WaitCycle)];

        Assert.NotEmpty(cycles);
        Assert.All(cycles, cycle => Assert.Equal([("blocks", cycleSize, (string?)null), ("trains", cycleSize, null)], cycle.Numbers.Select(number => (number.Name, (int)number.Value, number.Unit))));
        Assert.All(cycles, cycle => Assert.Equal(cycleSize, cycle.Trains.Count));
    }

    [Fact]
    public void T6_s_one_headed_train_runs_to_the_second_station_but_cannot_come_back()
    {
        Wire.TrainResult train = Assert.Single(TrainsOn(T6Wrong), candidate => candidate.Legs.Count == 1);

        Assert.Equal(("Train Station 48", "Train Station 49"), (train.Legs[0].From.Name, train.Legs[0].To.Name));
        Wire.UnpredictableLegResult back = Assert.Single(train.UnpredictableLegs);
        Assert.NotNull(back.From);
        Assert.NotNull(back.To);
        Assert.Equal(("Train Station 49", "Train Station 48", Wire.LegProblem.NoWay), (back.From.Name, back.To.Name, back.Why));
    }

    [Fact]
    public void A9_s_legs_keep_their_way_and_say_that_signals_keep_the_train_from_the_station()
    {
        TrainResponse train = Answer.Trains.Single(answered => answered.Id == Assert.Single(TrainsOn(A9Wrong)).Id);

        Assert.All(train.Legs, leg => Assert.Equal((LegProblem.StationUnreachableWithSignals, true), (leg.Problem, leg.Tracks.Count > 0)));
    }

    [Fact]
    public void T7_s_tie_is_unpredictable_on_the_leg_where_the_game_took_the_right_branch()
    {
        Wire.TrainResult train = Assert.Single(TrainsOn(T7));

        Assert.Equal(("Train Station 50", "Train Station 51"), (Assert.Single(train.Legs).From.Name, train.Legs[0].To.Name));
        Wire.UnpredictableLegResult tie = Assert.Single(train.UnpredictableLegs);
        Assert.NotNull(tie.From);
        Assert.NotNull(tie.To);
        Assert.Equal(("Train Station 51", "Train Station 50", Wire.LegProblem.EqualRoutes), (tie.From.Name, tie.To.Name, tie.Why));
        Assert.Empty(RisksOf(train));
    }

    [Theory]
    [InlineData(A13Right, 1)]
    [InlineData(T2Wrong, 2)]
    [InlineData(T2Right, 2)]
    public void A_two_headed_train_is_predicted_in_both_directions(string sign, int trains)
    {
        Wire.TrainResult[] twoHeaded = [.. TrainsOn(sign).Where(train => train.TwoHeaded)];

        Assert.Equal(trains, twoHeaded.Length);
        Assert.All(twoHeaded, train =>
        {
            Assert.Empty(train.UnpredictableLegs);
            Assert.Equal(2, train.Legs.Count);
            Assert.Equal((train.Legs[0].From.Station, train.Legs[0].To.Station), (train.Legs[1].To.Station, train.Legs[1].From.Station));
        });
    }

    private static IEnumerable<Wire.TrainResult> TrainsOn(string sign)
    {
        HashSet<string> ids = RailTestWorld.Layout.TrainsStoppingOn(RailTestWorld.Network(sign)).Select(train => train.Id.Id).ToHashSet();

        return Rails.Trains.Where(train => ids.Contains(train.Id));
    }

    private static IEnumerable<TrainRiskResponse> RisksOf(Wire.TrainResult train) =>
        Answer.Trains.Single(answered => answered.Id == train.Id).RiskIndexes.Select(index => Answer.TrainRisks[index]);

    private static string Describe(Wire.TrainResult train)
    {
        string risks = string.Join(",", RisksOf(train).GroupBy(risk => risk.Kind).Select(group => $"{group.Key}:{group.Count()}").Order(StringComparer.Ordinal));
        string unpredictable = string.Join(",", train.UnpredictableLegs.Select(leg => leg.Why.ToString()).Order(StringComparer.Ordinal));

        return $"{(train.TwoHeaded ? "two-headed" : "one-headed")} {train.Length}m risks=[{risks}] unpredictable=[{unpredictable}] legs={train.Legs.Count}";
    }
}
