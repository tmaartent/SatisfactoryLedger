namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record RiskKindResponse<TKind, TOrder>(
    TKind Kind,
    string Title,
    string Summary,
    string Source,
    string SourceUrl,
    TOrder Order,
    int Count,
    string? NotCheckedBecause)
    where TKind : struct, Enum
    where TOrder : struct, Enum;
