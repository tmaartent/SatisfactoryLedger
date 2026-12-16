namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailRiskReportResult<TKind, TOrder, TRisk>(
    string? NotCheckedBecause,
    IReadOnlyList<RailRiskKindDocument<TKind, TOrder>> Kinds,
    IReadOnlyList<TRisk> Risks)
    where TKind : struct, Enum
    where TOrder : struct, Enum;
