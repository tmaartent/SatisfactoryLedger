using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// A check's pass rate over the answers of the pooled cases (<see cref="RunComparison"/>), in the previous run and in
/// another. It <see cref="Fell"/> when it is lower now by more than the results' rounding.
/// </summary>
internal sealed record PooledRate(Check Check, double Before, double After)
{
    /// <summary>A rate within this of the previous one hasn't fallen: the results round rates to four places.</summary>
    private const double Rounding = 1e-4;

    public bool Fell => After < Before - Rounding;
}
