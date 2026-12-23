namespace SatisfactoryLedger.World.Domain.Risks;

public sealed record RiskKindCount<TKind>(TKind Kind, int Count, string? NotCheckedBecause = null)
    where TKind : struct, Enum;
