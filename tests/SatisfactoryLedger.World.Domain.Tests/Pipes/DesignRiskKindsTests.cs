using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A24")]
public class DesignRiskKindsTests
{
    public static TheoryData<DesignRiskKind> EveryKind => [.. Enum.GetValues<DesignRiskKind>()];

    public static TheoryData<KnownPipeFacts, DesignRiskKind[]> KindsThatNeedEachFact => new()
    {
        {
            KnownPipeFacts.PumpDirection,
            [DesignRiskKind.PumpBuiltBackwards, DesignRiskKind.NearTheLimit, DesignRiskKind.ShortOfHeadLift, DesignRiskKind.BufferTooHighToFill, DesignRiskKind.PumpThatLiftsNothing]
        },
        {
            KnownPipeFacts.PumpPowerAndValveDirection,
            [DesignRiskKind.PumpWithoutPower, DesignRiskKind.ValveBuiltBackwards, DesignRiskKind.SplitWithAnUnlimitedBranch]
        },
        {
            KnownPipeFacts.Gases,
            [DesignRiskKind.BuffersInARow, DesignRiskKind.BufferOnAGasLine, DesignRiskKind.PumpOnAGasLine]
        },
    };

    private static HandMadeLayout PumpedLine() => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0).Pump("pump", at: 0, outlet: "to the refinery").Pipe("to the refinery", bottom: 0)
        .Line("from the extractor", "pump", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    [Theory]
    [MemberData(nameof(EveryKind))]
    public void Every_kind_has_a_title_a_summary_and_its_pages(DesignRiskKind kind)
    {
        DesignRiskKindRow row = DesignRiskKinds.Of(kind);

        Assert.All([row.Title, row.Summary, row.Pages], text => Assert.False(string.IsNullOrWhiteSpace(text)));
    }

    [Theory]
    [MemberData(nameof(KindsThatNeedEachFact))]
    public void A_snapshot_that_lacks_a_fact_leaves_out_exactly_the_kinds_that_need_it(KnownPipeFacts missing, DesignRiskKind[] needIt)
    {
        DesignRiskReport report = PumpedLine().Without(missing).Risks();

        Assert.Equal(needIt.Order(), report.Unchecked.Keys.Order());
        Assert.All(report.Unchecked.Values, fact => Assert.Equal(missing, fact));
        Assert.DoesNotContain(report.Risks, risk => needIt.Contains(risk.Kind));
    }
}
