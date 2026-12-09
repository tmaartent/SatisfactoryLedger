using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A25")]
public class NeedlessPartsTests
{
    private static readonly DesignRisksResponse Report = SnapshotDesignRisks.For(PipeTestWorld.Document);

    [Theory]
    [InlineData("14 right", true)]
    [InlineData("14 wrong", false)]
    [InlineData("6 Right", false)]
    [InlineData("6 Wrong", false)]
    [InlineData("VOP", false)]
    public void A_pump_without_which_the_fluid_still_reaches_every_pipe_lifts_nothing(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.PumpThatLiftsNothing && network.Contains(risk.Piece)));
    }

    [Fact]
    public void The_unpowered_pump_that_lifts_something_stays_a_pump_without_power()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("6 Wrong");

        Assert.Contains(Report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower && network.Contains(risk.Piece));
    }

    [Fact]
    public void A_needless_part_says_where_it_stands_and_how_much_room_is_left_without_it()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("14 right");
        DesignRiskResponse pump = Assert.Single(Report.Risks, risk => risk.Kind == DesignRiskKind.PumpThatLiftsNothing && network.Contains(risk.Piece));

        Assert.Equal(["m"], pump.Numbers.Select(number => number.Unit));
        Assert.Equal("room left without it", Assert.Single(pump.Numbers).Name);
        Assert.False(pump.Unconnected);
        Assert.NotEmpty(pump.Machines);
    }

    [Fact]
    public void Each_needless_kind_has_a_title_a_summary_of_the_manual_and_its_page_and_how_often_it_hits()
    {
        DesignRiskKindResponse kind = Assert.Single(Report.Kinds, kind => kind.Kind == DesignRiskKind.PumpThatLiftsNothing);

        Assert.Equal(
            (DesignRiskKind.PumpThatLiftsNothing, "A pump that lifts nothing", "p. 7", 1, true),
            (kind.Kind, kind.Title, kind.Pages, kind.Count, kind.Checked));
        Assert.Equal(
            "Pumps don't add flow, and head lift doesn't stack: without this pump the fluid still reaches every pipe past it. A valve stops backflow without power.",
            kind.Summary);
    }

    [Fact]
    public void A_snapshot_that_does_not_say_which_way_pumps_push_leaves_the_kind_not_checked_with_the_design_risks_reason()
    {
        DesignRisksResponse report = SnapshotDesignRisks.For(PipeTestWorld.Document with { Pumps = null });

        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpThatLiftsNothing);
        DesignRiskKindResponse kind = Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.PumpThatLiftsNothing);
        Assert.Equal(
            (false, "The snapshot doesn't say which way its pumps push: import the save again to check this."),
            (kind.Checked, kind.NotCheckedBecause));
    }

    private static SnapshotDocument WithGasOn(string sign)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);
        return PipeTestWorld.Document with
        {
            Gases = [.. PipeTestWorld.Document.Gases ?? [], "Desc_NitrogenGas_C"],
            Buildables = [.. PipeTestWorld.Document.Buildables.Select(buildable => network.Contains(buildable.Id) && buildable.IsPipePiece
                ? buildable with { Contents = new Dictionary<string, decimal> { ["Desc_NitrogenGas_C"] = 1 } }
                : buildable)],
        };
    }

    [Fact]
    public void The_pipe_test_world_has_no_pump_on_a_gas_line()
    {
        DesignRiskKindResponse kind = Assert.Single(Report.Kinds, kind => kind.Kind == DesignRiskKind.PumpOnAGasLine);

        Assert.Equal(
            ("A pump on a gas line", "p. 5", 0, true),
            (kind.Title, kind.Pages, kind.Count, kind.Checked));
        Assert.Equal("Gas has no head lift, so a pump on it does nothing but draw power.", kind.Summary);
    }

    [Fact]
    public void A_pump_on_a_network_that_carries_a_gas_is_needless_and_no_pump_without_power()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("6 Wrong");
        DesignRisksResponse report = SnapshotDesignRisks.For(WithGasOn("6 Wrong"));

        Assert.Contains(report.Risks, risk => risk.Kind == DesignRiskKind.PumpOnAGasLine && network.Contains(risk.Piece));
        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower && network.Contains(risk.Piece));
        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpThatLiftsNothing && network.Contains(risk.Piece));
    }

    [Fact]
    public void A_snapshot_that_does_not_say_which_fluids_are_gases_leaves_the_gas_line_kind_not_checked()
    {
        DesignRisksResponse report = SnapshotDesignRisks.For(PipeTestWorld.Document with { Gases = null });

        DesignRiskKindResponse kind = Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.PumpOnAGasLine);
        Assert.False(kind.Checked);
        Assert.Equal("The snapshot doesn't say which fluids are gases: import the save again to check this.", kind.NotCheckedBecause);
    }
}
