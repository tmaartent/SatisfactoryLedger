using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class PassingSidingTooShortTests
{
    [Fact]
    public void A_64_m_train_is_too_long_for_a_40_m_passing_siding()
    {
        TrainRisk risk = Assert.Single(Of(Siding(metres: 40)));

        Assert.Equal(
            ("Copper Hill", "Coal Mine", TrainRiskSite.Signal, "into the siding", new PointInMetres(200, 0, 0)),
            (risk.From?.Name, risk.To?.Name, risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["Coal Express"], risk.Trains.Select(train => train.Id));
        Assert.Equal(
            [new DesignRiskNumber("train length", Metres: 64), new DesignRiskNumber("room", Metres: 40)],
            risk.Numbers.Select(number => number with { Metres = Math.Round(number.Metres!.Value, 1) }));
        Assert.Equal(["siding"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void A_64_m_train_fits_in_a_100_m_passing_siding()
    {
        Assert.Empty(Of(Siding(metres: 100)));
    }

    [Fact]
    public void Two_tracks_side_by_side_on_one_way_track_are_not_a_passing_siding()
    {
        RailLayout layout = Siding(metres: 40, build: builder => builder.Signal("one way", SignalKind.Block, "a", "west"));

        Assert.Empty(Of(layout));
    }

    [Fact]
    public void A_branch_that_leaves_for_other_track_is_not_a_passing_siding()
    {
        RailLayout layout = new RailLayoutBuilder()
            .Track("a").Track("west").Track("siding", 40).Track("east").Track("b").Track("back").Track("elsewhere", 60)
            .Line("a", "west", "siding", "east", "b", "back").Join("back", 1, "a", 0)
            .Join("west", 1, "elsewhere", 0)
            .Signal("into the siding", SignalKind.Block, "west", "siding")
            .Signal("out of the siding", SignalKind.Block, "siding", "east")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F F F", "Copper Hill", "Coal Mine")
            .Build();

        Assert.Empty(Of(layout));
    }

    private static RailLayout Siding(double metres, Action<RailLayoutBuilder>? build = null)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("west").Track("siding", metres).Track("east").Track("b").Track("back").Track("other side", metres + 20)
            .Line("a", "west", "siding", "east", "b", "back").Join("back", 1, "a", 0)
            .Join("west", 1, "other side", 0).Join("other side", 1, "east", 0)
            .Signal("into the siding", SignalKind.Block, "west", "siding")
            .Signal("out of the siding", SignalKind.Block, "siding", "east")
            .Station("Copper Hill", "a").Station("Coal Mine", "b")
            .Train("Coal Express", "L> F F F", "Copper Hill", "Coal Mine");
        build?.Invoke(builder);
        return builder.Build();
    }

    private static IEnumerable<TrainRisk> Of(RailLayout layout) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == TrainRiskKind.PassingSidingTooShort);
}
