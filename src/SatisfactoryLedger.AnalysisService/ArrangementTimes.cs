namespace SatisfactoryLedger.AnalysisService;

public sealed class ArrangementTimes
{
    public const string Section = "Arrangement";

    private static readonly TimeSpan LongestSolverTimeWorldAllows = TimeSpan.FromSeconds(600);

    public TimeSpan Cap { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan BackstopAboveEveryRunsDeadline => LongestSolverTimeWorldAllows + Cap + TimeSpan.FromMinutes(1);
}
