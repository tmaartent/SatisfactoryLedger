namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record GuardrailReport(IReadOnlyList<string> Problems, string Summary);
