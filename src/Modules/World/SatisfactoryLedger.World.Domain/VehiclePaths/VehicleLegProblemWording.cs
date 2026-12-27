using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehicleLegProblemWording
{
    extension(VehicleLegProblem problem)
    {
        public string Wording => problem switch
        {
            VehicleLegProblem.NoWay => LegProblem.NoWay.Wording,
            VehicleLegProblem.Tie => LegProblem.EqualRoutes.Wording,
            _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, "Not a vehicle leg's problem."),
        };
    }
}
