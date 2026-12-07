using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record PooledRate(Check Check, double Before, double After)
{
    public bool Fell => After < Before - EvalRun.RateRounding;
}
