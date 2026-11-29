using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>A changed case that passes a check less often than in the previous run (<see cref="RunComparison"/>).</summary>
internal sealed record Fall(string Case, Check Check, double Before, double After);
