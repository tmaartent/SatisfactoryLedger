using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record PooledRate(Check Check, double Before, double After)
{
    private const double ResultsRounding = 1e-4;

    public bool Fell => After < Before - ResultsRounding;
}
