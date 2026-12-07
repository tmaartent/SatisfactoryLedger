namespace SatisfactoryLedger.Assistant.Explaining;

internal sealed record ExplanationRequest(string SnapshotId, string Building, string? Recipe, HeldBack Limit, string? Model);
