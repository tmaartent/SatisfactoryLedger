namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record DesignRiskKindDocument(
    DesignRiskKind Kind,
    string Title,
    string Summary,
    string Pages,
    int Count,
    bool Checked,
    string? NotCheckedBecause = null);
