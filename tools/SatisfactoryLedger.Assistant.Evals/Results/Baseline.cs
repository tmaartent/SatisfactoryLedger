using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>The pass rate per check a run must reach (ADR-0035), taken from the run named, written only with --baseline.</summary>
internal sealed record Baseline(string Run, IReadOnlyDictionary<Check, double> PassRates);
