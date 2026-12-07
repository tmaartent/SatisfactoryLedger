using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record Baseline(string Run, IReadOnlyDictionary<Check, double> PassRates);
