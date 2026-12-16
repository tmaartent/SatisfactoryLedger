namespace SatisfactoryLedger.World.Domain.Arrangement;

public static class SolverTime
{
    public static bool OutOfTimeWithAnAnswer<T>(T? best, CancellationToken timeUp) => best is not null && timeUp.IsCancellationRequested;
}
