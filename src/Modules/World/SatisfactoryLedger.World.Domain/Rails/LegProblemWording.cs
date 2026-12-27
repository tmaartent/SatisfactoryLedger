namespace SatisfactoryLedger.World.Domain.Rails;

public static class LegProblemWording
{
    extension(LegProblem problem)
    {
        public string Wording => problem switch
        {
            LegProblem.EqualRoutes => "two routes of equal length, so not predicted",
            LegProblem.NoWay => "no path",
            LegProblem.NoTrainStation => "the train station is gone",
            LegProblem.StationUnreachableWithSignals =>
                "station unreachable with signals: there is a way, but the signals don't let the train take it",
            LegProblem.InvalidLocomotivePlacement => "invalid locomotive placement: the train can't drive itself",
            _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, "Not a leg's problem."),
        };
    }
}
