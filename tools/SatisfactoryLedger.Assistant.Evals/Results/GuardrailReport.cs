namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>What the guardrails found: every problem, none when they hold, and a line on what was checked.</summary>
internal sealed record GuardrailReport(IReadOnlyList<string> Problems, string Summary);
