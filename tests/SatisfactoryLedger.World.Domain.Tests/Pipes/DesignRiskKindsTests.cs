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
            [
                DesignRiskKind.PumpWithoutPower, DesignRiskKind.BuffersInARow, DesignRiskKind.NearTheLimit, DesignRiskKind.ShortOfHeadLift,
                DesignRiskKind.BufferTooHighToFill, DesignRiskKind.FullLineWithNoLoopBack, DesignRiskKind.FeedPipeBelowTheInput, DesignRiskKind.BufferOnAGasLine,
                DesignRiskKind.SecondaryOutputNotAtTheBottom, DesignRiskKind.SecondaryOutputFedBack, DesignRiskKind.MachinesPastAHeapServedLast,
                DesignRiskKind.PumpThatLiftsNothing, DesignRiskKind.PumpOnAGasLine,
            ]
        },
    };

    public static TheoryData<KnownPipeFacts, string> ReasonForEachSetOfMissingFacts => new()
    {
        {
            KnownPipeFacts.Gases,
            "The snapshot doesn't say which fluids are gases: import the save again to check this."
        },
        {
            KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases,
            "The snapshot doesn't say which way its pumps push, nor which fluids are gases: import the save again to check this."
        },
        {
            KnownPipeFacts.PumpDirection | KnownPipeFacts.PumpPowerAndValveDirection | KnownPipeFacts.Gases,
            "The snapshot doesn't say which way its pumps push, nor which pumps have power or which way its valves point, nor which fluids are gases: import the save again to check this."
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

    [Fact]
    public void A_kind_lacking_several_facts_stores_each_one_and_no_fact_it_has()
    {
        DesignRiskReport report = PumpedLine().Without(KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases).Risks();

        Assert.Equal(KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases, report.Unchecked[DesignRiskKind.NearTheLimit]);
        Assert.Equal(KnownPipeFacts.Gases, report.Unchecked[DesignRiskKind.PumpWithoutPower]);
    }

    [Theory]
    [MemberData(nameof(ReasonForEachSetOfMissingFacts))]
    public void A_reason_names_each_missing_fact_in_one_sentence_in_order(KnownPipeFacts missing, string reason) =>
        Assert.Equal(reason, DesignRiskKinds.NotCheckedBecause(missing));
}
