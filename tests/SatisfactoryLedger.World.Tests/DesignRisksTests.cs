using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain.Pipes;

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
}
