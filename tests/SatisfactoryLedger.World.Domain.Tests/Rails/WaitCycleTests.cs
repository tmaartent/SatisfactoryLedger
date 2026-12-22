using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class WaitCycleTests
{
    [Fact]
    public void Two_trains_with_opposite_timetables_on_two_way_track_split_into_blocks_meet_head_on_in_a_wait_cycle()
    {
        RailLayout layout = HeadOn(builder => builder
            .Signal("s1", SignalKind.Block, "west", "east")
            .Signal("s2", SignalKind.Block, "east", "west"));

        TrainRisk risk = Assert.Single(WaitCyclesIn(layout));

        Assert.Equal(
            (TrainRiskSite.Blocks, "east", (string?)null, (string?)null),
            (risk.Site, risk.SitsAt.Id, risk.From?.Name, risk.To?.Name));
        Assert.Equal(["Eastbound", "Westbound"], risk.Trains.Select(train => train.Id).Order(StringComparer.Ordinal));
        Assert.Equal(["east", "east loop back", "east loop out", "west", "west loop back", "west loop out"], risk.Tracks.Select(track => track.Id).Order(StringComparer.Ordinal));
        Assert.Equal([new DesignRiskNumber("blocks", Count: 2), new DesignRiskNumber("trains", Count: 2)], risk.Numbers);
    }

    [Fact]
    public void The_same_two_trains_on_two_way_track_of_one_block_are_no_wait_cycle()
    {
        Assert.Empty(WaitCyclesIn(HeadOn()));
    }

    [Fact]
    public void A_wait_cycle_names_each_of_its_trains()
    {
        RailLayout layout = HeadOn(builder => builder
            .Signal("s1", SignalKind.Block, "west", "east")
            .Signal("s2", SignalKind.Block, "east", "west"));
        RiskReport<TrainRiskKind, TrainRisk> report = TrainRisks.Find(layout);

        TrainRisk cycle = Assert.Single(report.Risks, risk => risk.Kind == TrainRiskKind.WaitCycle);
        Assert.Equal(layout.Trains.Select(train => train.Id.Id).Order(StringComparer.Ordinal), cycle.Trains.Select(train => train.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_wait_cycle_its_trains_share_counts_once_for_its_kind()
    {
        RailLayout layout = HeadOn(builder => builder
            .Signal("s1", SignalKind.Block, "west", "east")
            .Signal("s2", SignalKind.Block, "east", "west"));

        Assert.Equal(1, TrainRisks.Find(layout).Kinds.Single(kind => kind.Kind == TrainRiskKind.WaitCycle).Count);
    }

    [Theory]
    [InlineData(3, 1)]
    [InlineData(2, 0)]
    public void A_ring_of_three_blocks_is_a_wait_cycle_once_three_trains_drive_round_it(int trains, int waitCycles)
    {
        string[] tracks = ["a", "b", "c"];
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line(tracks).Join("c", 1, "a", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Signal("s2", SignalKind.Block, "b", "c")
            .Signal("s3", SignalKind.Block, "c", "a")
            .Station("Depot", "b").Station("Yard", "c");
        for (int train = 1; train <= trains; train++)
        {
            builder.Train($"train {train}", "L> F", "Depot", "Yard");
        }

        Assert.Equal(waitCycles, WaitCyclesIn(builder.Build()).Count());
    }

    [Fact]
    public void A_ring_is_no_wait_cycle_when_the_way_back_round_it_is_an_unpredictable_leg()
    {
        string[] tracks = ["a", "b", "c"];
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line(tracks).Join("c", 1, "a", 0)
            .Signal("s1", SignalKind.Block, "a", "b")
            .Signal("s2", SignalKind.Block, "b", "c")
            .Signal("s3", SignalKind.Block, "c", "a")
            .Station("Depot", "b").Station("Yard", "c");
        for (int train = 1; train <= 3; train++)
        {
            builder.Train($"train {train}", "L> F", "Depot", "Yard", "Dismantled");
        }

        Assert.Empty(WaitCyclesIn(builder.Build()));
    }

    [Fact]
    public void Three_trains_each_crossing_one_step_of_a_triangle_of_junctions_wait_in_a_circle()
    {
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("x").Track("y").Track("z").Line("x", "y", "z").Join("z", 1, "x", 0)
            .Signal("x-y", SignalKind.Block, "x", "y")
            .Signal("y-z", SignalKind.Block, "y", "z")
            .Signal("z-x", SignalKind.Block, "z", "x");
        foreach ((string train, string from, string to) in new[] { ("1", "y", "x"), ("2", "z", "y"), ("3", "x", "z") })
        {
            builder.Track($"loop {train} a").Track($"loop {train} b")
                .Join(from, 1, $"loop {train} a", 0).Line($"loop {train} a", $"loop {train} b").Join($"loop {train} b", 1, to, 0)
                .Signal($"{from}-loop {train}", SignalKind.Block, from, $"loop {train} a")
                .Signal($"loop {train}-{to}", SignalKind.Block, $"loop {train} b", to)
                .Station($"P{train}", $"loop {train} a").Station($"Q{train}", $"loop {train} b")
                .Train($"train {train}", "L> F", $"P{train}", $"Q{train}");
        }

        TrainRisk risk = Assert.Single(WaitCyclesIn(builder.Build()), risk => risk.Tracks.Count == 3);

        Assert.Equal(["train 1", "train 2", "train 3"], risk.Trains.Select(train => train.Id).Order(StringComparer.Ordinal));
        Assert.Equal(["x", "y", "z"], risk.Tracks.Select(track => track.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_train_that_never_leaves_one_block_of_a_ring_waits_in_none_of_its_steps()
    {
        RailLayoutBuilder builder = Triangle();
        builder.Train("train 1", "L> F", "A", "B").Train("train 2", "L> F", "A", "B");
        ShuttleInsideY(builder, "3");

        Assert.Empty(WaitCyclesIn(builder.Build()));
    }

    [Fact]
    public void A_ring_is_a_wait_cycle_once_each_of_its_blocks_has_a_train_of_its_own_waiting_there_for_the_next()
    {
        RailLayoutBuilder builder = Triangle();
        builder.Train("train 1", "L> F", "A", "B").Train("train 2", "L> F", "A", "B").Train("train 3", "L> F", "A", "B");

        TrainRisk risk = Assert.Single(WaitCyclesIn(builder.Build()));

        Assert.Equal(["train 1", "train 2", "train 3"], risk.Trains.Select(train => train.Id).Order(StringComparer.Ordinal));
    }

    private static RailLayoutBuilder Triangle() => new RailLayoutBuilder()
        .Track("a").Track("a other way").Track("b").Track("b other way").Track("y").Track("y other way")
        .Join("a", 1, "a other way", 1).Join("a other way", 0, "b", 0)
        .Join("b", 1, "b other way", 1).Join("b other way", 0, "y", 0)
        .Join("y", 1, "y other way", 1).Join("y other way", 0, "a", 0)
        .Signal("a-b", SignalKind.Block, "a other way", "b")
        .Signal("b-y", SignalKind.Block, "b other way", "y")
        .Signal("y-a", SignalKind.Block, "y other way", "a")
        .Station("A", "a").Station("B", "b").Station("Y", "y")
        .Station("A other way", "a other way").Station("B other way", "b other way").Station("Y other way", "y other way");

    private static void ShuttleInsideY(RailLayoutBuilder builder, string name) => builder
        .Track($"{name} out", 1000).Track($"{name} back", 1000)
        .Join("y", 1, $"{name} out", 0).Line($"{name} out", $"{name} back").Join($"{name} back", 1, $"{name} out", 0)
        .Station($"P{name}", $"{name} out").Station($"Q{name}", $"{name} back")
        .Train($"shuttle {name}", "L> F", $"P{name}", $"Q{name}");

    private static RailLayout HeadOn(Action<RailLayoutBuilder>? build = null)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("west").Track("east").Line("west", "east")
            .Track("west loop out").Track("west loop back")
            .Join("west", 0, "west loop out", 0).Line("west loop out", "west loop back").Join("west loop back", 1, "west", 0)
            .Track("east loop out").Track("east loop back")
            .Join("east", 1, "east loop out", 0).Line("east loop out", "east loop back").Join("east loop back", 1, "east", 1)
            .Station("West", "west").Station("East", "east")
            .Train("Eastbound", "L> F", "West", "East")
            .Train("Westbound", "L> F", "East", "West");
        build?.Invoke(builder);
        return builder.Build();
    }

    private static IEnumerable<TrainRisk> WaitCyclesIn(RailLayout layout) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == TrainRiskKind.WaitCycle);
}
