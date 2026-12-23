namespace SatisfactoryLedger.World.Contracts.Risks;

public sealed record RiskKindDocument<TKind, TOrder>(
    TKind Kind,
    string Title,
    string Summary,
    string Source,
    string SourceUrl,
    TOrder Order,
    int Count,
    string? NotCheckedBecause = null)
    where TKind : struct, Enum
    where TOrder : struct, Enum;
