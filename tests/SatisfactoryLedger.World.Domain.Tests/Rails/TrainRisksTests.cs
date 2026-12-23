using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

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

        RiskReport<TrainRiskKind, TrainRisk> report = TrainRisks.Find(layout);

        Assert.Equal([TrainRiskKind.InvalidLocomotivePlacement], report.Risks.Where(risk => risk.Trains.Contains(layout.Trains.Single(train => train.Name == "Stuck").Id)).Select(risk => risk.Kind));
        Assert.DoesNotContain(report.Risks, risk => risk.Kind == TrainRiskKind.WaitCycle);
    }

    [Fact]
    public void A_layout_with_its_trains_checks_the_whole_family()
    {
        Assert.Null(TrainRisks.Find(new RailLayoutBuilder().Track("a").Build()).NotCheckedBecause);
    }
}
