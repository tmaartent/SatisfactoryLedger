namespace SatisfactoryLedger.World.Domain.Risks;

public sealed record RiskReport<TKind, TRisk>(
    string? NotCheckedBecause,
    IReadOnlyList<RiskKindCount<TKind>> Kinds,
    IReadOnlyList<TRisk> Risks)
    where TKind : struct, Enum
    where TRisk : IRisk<TKind>;
