using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class LegProblemWordingTests
{
    [Fact]
    public void A_leg_to_a_train_station_that_is_no_longer_built_says_so() =>
        Assert.Equal("the train station is gone", LegProblem.NoTrainStation.Wording);

    [Fact]
    public void Every_problem_of_a_trains_leg_has_its_wording() =>
        Assert.All(Enum.GetValues<LegProblem>(), problem => Assert.NotEmpty(problem.Wording));
}
