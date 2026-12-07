namespace SatisfactoryLedger.Assistant.Explaining;

internal sealed record ExplanationResponse(string Text, string? Model, FactsResponse Facts, IReadOnlyList<string> UnsupportedNumbers);
