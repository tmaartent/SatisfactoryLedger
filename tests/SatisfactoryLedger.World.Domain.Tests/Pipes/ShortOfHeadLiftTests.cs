using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A24")]
public class ShortOfHeadLiftTests
{
    private static HandMadeLayout Climb(double top, bool gas = false) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0, gas: gas).Pipe("riser", bottom: 0, top: top, gas: gas).Pipe("to the refinery", bottom: 0, gas: gas)
        .Line("from the extractor", "riser", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    private static List<DesignRisk> Short(RiskReport<DesignRiskKind, DesignRisk> report) =>
        [.. report.Risks.Where(risk => risk.Kind == DesignRiskKind.ShortOfHeadLift)];

    [Fact]
    public void A_pipe_whose_top_is_above_the_max_head_lift_is_reported_once_with_how_far_short()
    {
        DesignRisk risk = Assert.Single(Short(Climb(top: 15).Risks()));

        Assert.Equal("riser", risk.Piece.Id);
        DesignRiskNumber number = Assert.Single(risk.Numbers);
        Assert.Equal("how far short", number.Name);
        Assert.Equal(4.0, number.Metres!.Value, precision: 2);
    }

    [Fact]
    public void A_pipe_near_the_limit_is_not_short_of_head_lift()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = Climb(top: 10.5).Risks();

        Assert.Empty(Short(report));
        Assert.Contains(report.Risks, risk => risk.Kind == DesignRiskKind.NearTheLimit);
    }

    [Fact]
    public void A_pipe_on_a_gas_line_is_never_short_of_head_lift()
    {
        Assert.Empty(Short(Climb(top: 15, gas: true).Risks()));
    }

    [Fact]
    public void Without_the_facts_near_the_limit_needs_the_kind_is_not_checked_for_the_same_reason()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = Climb(top: 15).Without(KnownPipeFacts.PumpDirection).Risks();

        Assert.Empty(Short(report));
        Assert.NotNull(report.KindOf(DesignRiskKind.ShortOfHeadLift).NotCheckedBecause);
        Assert.Equal(report.KindOf(DesignRiskKind.NearTheLimit).NotCheckedBecause, report.KindOf(DesignRiskKind.ShortOfHeadLift).NotCheckedBecause);
    }
}
