namespace SatisfactoryLedger.Assistant.Evals.Checks;

/// <summary>One check of one explanation: whether it passed, and why not when it didn't.</summary>
internal sealed record CheckOutcome(string Check, bool Passed, string? Why = null);
