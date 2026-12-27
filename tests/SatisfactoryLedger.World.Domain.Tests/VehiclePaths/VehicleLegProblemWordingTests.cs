using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class VehicleLegProblemWordingTests
{
    [Fact]
    public void A_vehicles_leg_is_worded_as_a_trains() => Assert.Equal(
        [(VehicleLegProblem.NoWay, "no path"), (VehicleLegProblem.Tie, "two routes of equal length, so not predicted")],
        Enum.GetValues<VehicleLegProblem>().Select(problem => (problem, problem.Wording)));
}
