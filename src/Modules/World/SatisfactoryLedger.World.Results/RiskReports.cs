using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Results;

internal static class RiskReports
{
    public static RiskReportResult<TWireKind, TWireOrder, TStored> DocumentOf<TKind, TOrder, TRisk, TWireKind, TWireOrder, TStored>(
        RiskReport<TKind, TRisk> report, Func<TKind, RiskKindRow<TOrder>> rowOf, Func<TRisk, TStored> riskOf)
        where TKind : struct, Enum
        where TOrder : struct, Enum
        where TRisk : IRisk<TKind>
        where TWireKind : struct, Enum
        where TWireOrder : struct, Enum =>
        new(
            report.NotCheckedBecause,
            [
                .. report.Kinds.Select(kind => (kind.Kind, kind.Count, Row: rowOf(kind.Kind))).Select(kind => new RiskKindDocument<TWireKind, TWireOrder>(
                    kind.Kind.As<TWireKind>(),
                    kind.Row.Title,
                    kind.Row.Summary,
                    kind.Row.Source,
                    kind.Row.SourceUrl.AbsoluteUri,
                    kind.Row.Order.As<TWireOrder>(),
                    kind.Count)),
            ],
            [.. report.Risks.Select(riskOf)]);
}
