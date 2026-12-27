using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;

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
    public void Every_kind_has_a_title_a_summary_and_its_pages_in_the_manual(DesignRiskKind kind)
    {
        RiskKindRow<DesignRiskOrder> row = DesignRiskKinds.Of(kind);

        Assert.All([row.Title, row.Summary], text => Assert.False(string.IsNullOrWhiteSpace(text)));
        Assert.Matches(@"^Pipeline Manual, pp?\. \d+(, \d+)*$", row.Source);
        Assert.EndsWith("/Pipeline_Manual.pdf", row.SourceUrl.AbsolutePath, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(KindsThatNeedEachFact))]
    public void A_snapshot_that_lacks_a_fact_leaves_out_exactly_the_kinds_that_need_it(KnownPipeFacts missing, DesignRiskKind[] needIt)
    {
        RiskReport<DesignRiskKind, DesignRisk> report = PumpedLine().Without(missing).Risks();

        Assert.Equal(needIt.Order(), report.Kinds.Where(kind => kind.NotCheckedBecause is not null).Select(kind => kind.Kind).Order());
        Assert.All(needIt, kind => Assert.Equal(DesignRiskKinds.NotCheckedBecause(missing), report.KindOf(kind).NotCheckedBecause));
        Assert.DoesNotContain(report.Risks, risk => needIt.Contains(risk.Kind));
    }

    [Fact]
    public void A_kind_lacking_several_facts_names_each_one_and_no_fact_it_has()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = PumpedLine().Without(KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases).Risks();

        Assert.Equal(DesignRiskKinds.NotCheckedBecause(KnownPipeFacts.PumpDirection | KnownPipeFacts.Gases), report.KindOf(DesignRiskKind.NearTheLimit).NotCheckedBecause);
        Assert.Equal(DesignRiskKinds.NotCheckedBecause(KnownPipeFacts.Gases), report.KindOf(DesignRiskKind.PumpWithoutPower).NotCheckedBecause);
    }

    [Fact]
    public void The_report_counts_each_kind_and_lists_every_kind_in_their_order_with_or_without_risks()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = new HandMadeLayout()
            .Pipe("from the extractor", bottom: 0).Pump("dead pump", at: 0, outlet: "to the refinery", powered: false).Pipe("to the refinery", bottom: 0)
            .Line("from the extractor", "dead pump", "to the refinery")
            .Output("extractor", "from the extractor", at: 0)
            .Input("refinery", "to the refinery", at: 0)
            .Risks();

        Assert.Equal(
            [
                (DesignRiskKind.ShortOfHeadLift, DesignRiskOrder.StopsTheFlow),
                (DesignRiskKind.PumpWithoutPower, DesignRiskOrder.StopsTheFlow),
                (DesignRiskKind.PumpBuiltBackwards, DesignRiskOrder.StopsTheFlow),
                (DesignRiskKind.NearTheLimit, DesignRiskOrder.CanStopAMachineLater),
                (DesignRiskKind.SecondaryOutputNotAtTheBottom, DesignRiskOrder.CanStopAMachineLater),
                (DesignRiskKind.SecondaryOutputFedBack, DesignRiskOrder.CanStopAMachineLater),
                (DesignRiskKind.ValveBuiltBackwards, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.SplitWithAnUnlimitedBranch, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.FullLineWithNoLoopBack, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.FeedPipeBelowTheInput, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.MachinesPastAHeapServedLast, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.BufferTooHighToFill, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.BuffersInARow, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.BufferOnAGasLine, DesignRiskOrder.WorksBadly),
                (DesignRiskKind.PumpThatLiftsNothing, DesignRiskOrder.Needless),
                (DesignRiskKind.PumpOnAGasLine, DesignRiskOrder.Needless),
            ],
            report.Kinds.Select(kind => (kind.Kind, DesignRiskKinds.Of(kind.Kind).Order)));
        Assert.Equal(1, report.Kinds.Single(kind => kind.Kind == DesignRiskKind.PumpWithoutPower).Count);
        Assert.Equal(0, report.Kinds.Single(kind => kind.Kind == DesignRiskKind.BufferOnAGasLine).Count);
        Assert.All(report.Kinds, kind => Assert.Null(kind.NotCheckedBecause));
        Assert.Null(report.NotCheckedBecause);
    }

    [Fact]
    public void The_report_lists_the_risks_in_the_order_of_their_kinds_the_needless_ones_last()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = new HandMadeLayout()
            .Pipe("from the extractor", bottom: 0).Pump("needless pump", at: 0, outlet: "to the refinery").Pipe("to the refinery", bottom: 0)
            .Line("from the extractor", "needless pump", "to the refinery")
            .Output("extractor", "from the extractor", at: 0)
            .Input("refinery", "to the refinery", at: 0)
            .Pipe("gas in", bottom: 0, gas: true).Buffer("gas buffer", at: 0, top: 5, gas: true)
            .Line("gas in", "gas buffer")
            .Risks();

        Assert.Equal([DesignRiskKind.BufferOnAGasLine, DesignRiskKind.PumpThatLiftsNothing], report.Risks.Select(risk => risk.Kind));
    }

    [Theory]
    [MemberData(nameof(ReasonForEachSetOfMissingFacts))]
    public void A_reason_names_each_missing_fact_in_one_sentence_in_order(KnownPipeFacts missing, string reason) =>
        Assert.Equal(reason, DesignRiskKinds.NotCheckedBecause(missing));
}
