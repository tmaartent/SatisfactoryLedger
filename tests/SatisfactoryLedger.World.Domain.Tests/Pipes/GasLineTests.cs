using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A24")]
public class GasLineTests
{
    private const string Water = "Desc_Water_C";

    public static TheoryData<DesignRiskKind> KindsThatLeaveOutGasLines =>
    [
        DesignRiskKind.NearTheLimit,
        DesignRiskKind.BufferTooHighToFill,
        DesignRiskKind.BuffersInARow,
        DesignRiskKind.SecondaryOutputNotAtTheBottom,
        DesignRiskKind.SecondaryOutputFedBack,
        DesignRiskKind.FullLineWithNoLoopBack,
        DesignRiskKind.PumpThatLiftsNothing,
    ];

    [Theory]
    [MemberData(nameof(KindsThatLeaveOutGasLines))]
    public void The_kind_is_reported_on_a_liquid_line_built_for_it(DesignRiskKind kind)
    {
        Assert.Contains(LineFor(kind, gas: false).Risks().Risks, risk => risk.Kind == kind);
    }

    [Theory]
    [MemberData(nameof(KindsThatLeaveOutGasLines))]
    public void The_kind_is_not_reported_on_the_same_line_carrying_gas(DesignRiskKind kind)
    {
        Assert.DoesNotContain(LineFor(kind, gas: true).Risks().Risks, risk => risk.Kind == kind);
    }

    [Fact]
    public void A_fluid_buffer_on_a_liquid_line_is_not_on_a_gas_line()
    {
        Assert.DoesNotContain(Buffered(top: 5, gas: false).Risks().Risks, risk => risk.Kind == DesignRiskKind.BufferOnAGasLine);
    }

    [Fact]
    public void A_fluid_buffer_on_a_gas_line_is_reported()
    {
        Assert.Contains(Buffered(top: 5, gas: true).Risks().Risks, risk => risk.Kind == DesignRiskKind.BufferOnAGasLine);
    }

    private static HandMadeLayout LineFor(DesignRiskKind kind, bool gas) => kind switch
    {
        DesignRiskKind.NearTheLimit => Climb(top: 10.5, gas),
        DesignRiskKind.BufferTooHighToFill => Buffered(top: 12, gas),
        DesignRiskKind.BuffersInARow => TwoBuffersInARow(gas),
        DesignRiskKind.SecondaryOutputNotAtTheBottom or DesignRiskKind.SecondaryOutputFedBack => SecondaryOutputAbove(gas),
        DesignRiskKind.FullLineWithNoLoopBack => FullMk2Tree(gas),
        DesignRiskKind.PumpThatLiftsNothing => PumpedLevel(gas),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No line built for this kind."),
    };

    private static HandMadeLayout Climb(double top, bool gas) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0, gas: gas).Pipe("riser", bottom: 0, top: top, gas: gas).Pipe("to the refinery", bottom: 0, gas: gas)
        .Line("from the extractor", "riser", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    private static HandMadeLayout PumpedLevel(bool gas) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0, gas: gas).Pump("pump", at: 0, outlet: "to the refinery", gas: gas).Pipe("to the refinery", bottom: 0, gas: gas)
        .Line("from the extractor", "pump", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    private static HandMadeLayout Buffered(double top, bool gas) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0, gas: gas).Buffer("buffer", at: 0, top: top, gas: gas).Pipe("to the refinery", bottom: 0, gas: gas)
        .Line("from the extractor", "buffer", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    private static HandMadeLayout TwoBuffersInARow(bool gas) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0, gas: gas).Buffer("first buffer", at: 0, top: 5, gas: gas).Pipe("between", bottom: 0, gas: gas)
        .Buffer("second buffer", at: 0, top: 5, gas: gas).Pipe("to the refinery", bottom: 0, gas: gas)
        .Line("from the extractor", "first buffer", "between", "second buffer", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    private static HandMadeLayout SecondaryOutputAbove(bool gas) => new HandMadeLayout()
        .Pipe("from the refinery", bottom: 5, gas: gas).Pipe("from the extractor", bottom: 0, gas: gas)
        .Junction("tee", at: 0, gas: gas).Pipe("to the plant", bottom: 0, gas: gas)
        .Line("from the refinery", "tee", "to the plant").Line("from the extractor", "tee")
        .Output("refinery", "from the refinery", at: 5, perMinute: 30, fluid: Water, secondary: true)
        .Output("extractor", "from the extractor", at: 0, perMinute: 120, fluid: Water)
        .Input("plant", "to the plant", at: 0, perMinute: 100, fluid: Water)
        .EndHeight("from the refinery", "tee", 5)
        .EndHeight("from the extractor", "tee", 0);

    private static HandMadeLayout FullMk2Tree(bool gas) => new HandMadeLayout()
        .Pipe("trunk", bottom: 0, gas: gas, mk2: true).Junction("tee", at: 0, gas: gas)
        .Pipe("to the first", bottom: 0, gas: gas).Pipe("to the second", bottom: 0, gas: gas)
        .Line("trunk", "tee", "to the first").Line("tee", "to the second")
        .Output("extractors", "trunk", at: 0, perMinute: 600, fluid: Water)
        .Input("first refinery", "to the first", at: 0, perMinute: 300, fluid: Water)
        .Input("second refinery", "to the second", at: 0, perMinute: 300, fluid: Water);
}
