namespace SatisfactoryLedger.AnalysisService;

public sealed class ArrangementTimes
{
    public const string Section = "Arrangement";

    private static readonly TimeSpan LongestSolverTimeWorldAllows = TimeSpan.FromSeconds(600);

    public TimeSpan MakingAndStoringTime { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan HandlerTimeout => LongestSolverTimeWorldAllows + MakingAndStoringTime + TimeSpan.FromMinutes(1);
}
