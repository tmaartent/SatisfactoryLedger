using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A25")]
public class PumpOnAGasLineTests
{
    private static HandMadeLayout Line(bool gas, bool powered = true) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0, gas: gas).Pump("pump", at: 0, outlet: "to the refinery", powered: powered, gas: gas).Pipe("to the refinery", bottom: 0, gas: gas)
        .Line("from the extractor", "pump", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    private static List<NeedlessPart> OnAGasLine(DesignRiskReport report) =>
        [.. report.NeedlessParts.Where(part => part.Kind == NeedlessPartKind.PumpOnAGasLine)];

    [Fact]
    public void A_powered_pump_on_a_gas_line_is_reported()
    {
        Assert.Equal(["pump"], OnAGasLine(Line(gas: true).Risks()).Select(part => part.Piece.Id));
    }

    [Fact]
    public void An_unpowered_pump_on_a_gas_line_is_reported_and_is_no_pump_without_power()
    {
        DesignRiskReport report = Line(gas: true, powered: false).Risks();

        Assert.Single(OnAGasLine(report));
        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower);
    }

    [Fact]
    public void A_pump_on_a_liquid_line_is_not_this_kind()
    {
        Assert.Empty(OnAGasLine(Line(gas: false).Risks()));
    }

    [Fact]
    public void An_unpowered_pump_on_a_liquid_line_is_still_a_pump_without_power()
    {
        Assert.Contains(Line(gas: false, powered: false).Risks().Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower);
    }

    [Fact]
    public void A_pump_on_a_gas_line_is_never_also_a_pump_that_lifts_nothing()
    {
        Assert.DoesNotContain(Line(gas: true).Risks().NeedlessParts, part => part.Kind == NeedlessPartKind.PumpThatLiftsNothing);
    }

    [Fact]
    public void Without_the_gas_facts_the_kind_is_not_checked()
    {
        DesignRiskReport report = Line(gas: true).Without(KnownPipeFacts.Gases).Risks();

        Assert.Empty(OnAGasLine(report));
        Assert.Equal(KnownPipeFacts.Gases, report.NeedlessUnchecked[NeedlessPartKind.PumpOnAGasLine]);
    }
}
