namespace SatisfactoryLedger.World.Contracts.Risks;

public sealed record RiskReportResult<TKind, TOrder, TRisk>(
    string? NotCheckedBecause,
    IReadOnlyList<RiskKindDocument<TKind, TOrder>> Kinds,
    IReadOnlyList<TRisk> Risks)
    where TKind : struct, Enum
    where TOrder : struct, Enum;
