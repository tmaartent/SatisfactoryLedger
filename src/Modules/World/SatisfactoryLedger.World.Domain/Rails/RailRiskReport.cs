namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailRiskReport<TKind, TRisk>(
    string? NotCheckedBecause,
    IReadOnlyList<RailRiskKindCount<TKind>> Kinds,
    IReadOnlyList<TRisk> Risks)
    where TKind : struct, Enum
    where TRisk : IRailRisk<TKind>;
