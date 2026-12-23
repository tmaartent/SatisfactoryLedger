using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A29")]
public class TruckTestWorldDesignRisksTests
{
    private static readonly IReadOnlyList<VehiclePathDesignRisk> Risks = VehiclePathDesignRisks.Find(Layout).Risks;

    [Fact]
    public void E1s_and_V4s_stations_are_the_ones_off_the_paths()
    {
        Assert.Equal(
            [("E1 BUILT BEFORE", 15), ("Not connected station", 22)],
            Risks
                .Where(risk => risk.Kind == VehiclePathDesignRiskKind.StationOffThePaths)
                .Select(risk => (risk.Station!, Math.Round(Assert.Single(risk.Numbers).Metres!.Value)))
                .Order());
    }

    [Fact]
    public void The_piece_off_B3s_loop_ends_in_a_dead_end_that_paths_only_arrive_at()
    {
        VehiclePathDesignRisk b5 = Assert.Single(Risks, risk => risk.SitsAt.Id.EndsWith("_2147030070", StringComparison.Ordinal));

        Assert.Equal((VehiclePathDesignRiskKind.DeadEnd, DeadEndWay.OnlyArrive, false), (b5.Kind, b5.Way, b5.Unused));
        Assert.Equal([Path("2147030124")], b5.Paths);
    }

    [Theory]
    [InlineData("IO")]
    [InlineData("E1")]
    [InlineData("R1")]
    [InlineData("r2")]
    public void A_working_route_has_no_design_risk_on_its_network(string vehicle)
    {
        VehiclePathNetwork network = NetworkOf(Vehicle(vehicle));

        Assert.DoesNotContain(Risks, risk => network.Nodes.Contains(risk.SitsAt) || network.Stations.Any(station => station.Id == risk.SitsAt));
    }
}
