namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailRiskKindCount<TKind>(TKind Kind, int Count)
    where TKind : struct, Enum;
