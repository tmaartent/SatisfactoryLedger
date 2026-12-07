namespace SatisfactoryLedger.Assistant.Evals.Checks;

internal sealed record CheckOutcome(Check Check, bool Passed, string? Why = null);
