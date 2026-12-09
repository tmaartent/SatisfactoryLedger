using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record ConfirmRun(string Against, IReadOnlyDictionary<Check, double> PassRates);
