using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class TrainRisksTests
{
    [Theory]
    [InlineData]
    [InlineData("Copper Hill")]
    public void A_train_with_no_timetable_or_one_stop_has_no_risks_even_with_no_locomotive(params string[] stops)
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Station("Copper Hill", "a")
            .Train("Hand Driven", "F F", stops)
            .Build();

        Assert.Empty(TrainRisks.Find(layout).Risks);
    }

    [Fact]
    public void A_trains_risks_come_in_order_the_games_train_errors_first()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("b").Line("a", "b")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F", "Copper Hill", "Coal Mine")
            .Train("Stuck", "F F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Equal(
            [TrainRiskKind.NoPath, TrainRiskKind.InvalidLocomotivePlacement],
            TrainRisks.Find(layout).Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void A_train_with_an_invalid_locomotive_placement_gets_only_that_risk_and_waits_in_no_cycle()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("west").Track("east").Line("west", "east")
            .BufferStop("west stop", "west", 0).BufferStop("east stop", "east", 1)
            .Signal("s1", SignalKind.Block, "west", "east")
            .Signal("s2", SignalKind.Block, "east", "west")
            .Station("West", "west").Station("East", "east")
            .Train("Eastbound", "L> F <L", "West", "East")
            .Train("Stuck", "F L>", "East", "West")
            .Build();

        TrainRiskReport report = TrainRisks.Find(layout);

        Assert.Equal([TrainRiskKind.InvalidLocomotivePlacement], report.Of(layout.Trains.Single(train => train.Name == "Stuck")).Select(risk => risk.Kind));
        Assert.DoesNotContain(report.Risks, risk => risk.Kind == TrainRiskKind.WaitCycle);
    }

    [Fact]
    public void A_layout_with_its_trains_checks_every_kind()
    {
        Assert.Empty(TrainRisks.Find(new RailLayoutBuilder().Track("a").Build()).NotChecked);
    }

    [Fact]
    public void Before_trains_were_read_every_kind_is_not_checked_with_why()
    {
        IReadOnlyDictionary<TrainRiskKind, string> notChecked = TrainRiskReport.WithoutTrains.NotChecked;

        Assert.Equal(Enum.GetValues<TrainRiskKind>(), notChecked.Keys.Order());
        Assert.All(notChecked.Values, reason => Assert.Equal("The snapshot was read before trains were read: import the save again to check this.", reason));
    }
}
