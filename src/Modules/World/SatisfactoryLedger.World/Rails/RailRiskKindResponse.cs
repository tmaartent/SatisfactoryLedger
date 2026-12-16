namespace SatisfactoryLedger.World.Rails;

internal sealed record RailRiskKindResponse<TKind, TOrder>(
    TKind Kind,
    string Title,
    string Summary,
    string Source,
    string SourceUrl,
    TOrder Order,
    int Count)
    where TKind : struct, Enum
    where TOrder : struct, Enum;
