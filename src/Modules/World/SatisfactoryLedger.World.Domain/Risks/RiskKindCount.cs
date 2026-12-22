namespace SatisfactoryLedger.World.Domain.Risks;

public sealed record RiskKindCount<TKind>(TKind Kind, int Count)
    where TKind : struct, Enum;
