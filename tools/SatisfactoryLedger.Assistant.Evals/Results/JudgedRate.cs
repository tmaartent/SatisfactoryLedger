namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record JudgedRate(double Before, double After)
{
    public bool Fell => After < Before - EvalRun.RateRounding;

    public bool Rose => After > Before + EvalRun.RateRounding;
}
