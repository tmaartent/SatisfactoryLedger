using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

/// <summary>
/// The design risks of a snapshot (#133): patterns in a pipe network the Pipeline Manual says will fail, on the pipe
/// test world, where each is built once wrong and once right.
/// </summary>
public class DesignRisksTests
{
    private static readonly DesignRisksResponse Report = SnapshotDesignRisks.For(PipeTestWorld.Document);

    [Theory]
    [InlineData("6 Wrong", true)]
    [InlineData("6 Right", false)]
    public void A_pump_with_no_power_line_is_a_design_risk(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.PumpWithoutPower && network.Contains(risk.Piece)));
    }

    [Fact]
    public void A_design_risk_names_the_machines_on_its_network_and_that_it_is_connected()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("6 Wrong");
        DesignRiskResponse pump = Assert.Single(Report.Risks, risk => network.Contains(risk.Piece));

        Assert.Equal(["Build_Packager_C", "Build_WaterPump_C"], pump.Machines.Select(machine => machine.ClassName).Order(StringComparer.Ordinal));
        Assert.False(pump.Unconnected);
    }

    [Fact]
    public void Each_kind_has_a_title_a_summary_of_the_manual_and_its_pages_and_how_often_it_hits()
    {
        DesignRiskKindResponse pump = Assert.Single(Report.Kinds, kind => kind.Kind == DesignRiskKind.PumpWithoutPower);

        Assert.Equal(("A pump without power", "pp. 5, 7", 1, true), (pump.Title, pump.Pages, pump.Count, pump.Checked));
        Assert.NotEmpty(pump.Summary);
    }

    [Fact]
    public void A_snapshot_that_does_not_say_whether_pumps_have_power_leaves_the_check_out()
    {
        SnapshotDocument before16 = PipeTestWorld.Document with
        {
            Buildables = [.. PipeTestWorld.Document.Buildables.Select(buildable => buildable with { HasPowerConnection = null })],
        };

        DesignRisksResponse report = SnapshotDesignRisks.For(before16);

        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower);
        Assert.False(Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.PumpWithoutPower).Checked);
    }

    [Fact]
    public void A_design_risk_says_where_its_piece_stands_in_metres()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("6 Wrong");
        DesignRiskResponse pump = Assert.Single(Report.Risks, risk => network.Contains(risk.Piece));
        PositionDocument stands = PipeTestWorld.Document.Buildables.Single(buildable => buildable.Id == pump.Piece).Position!;

        Assert.Equal(new DesignRiskPosition(stands.X / 100, stands.Y / 100, stands.Z / 100), pump.Position);
    }
}
