using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Results;

internal static class RiskReports
{
    private const int MetreDecimals = 1;
    private const int PercentDecimals = 1;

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
                .. report.Kinds.Select(kind => (kind.Kind, kind.Count, kind.NotCheckedBecause, Row: rowOf(kind.Kind))).Select(kind => new RiskKindDocument<TWireKind, TWireOrder>(
                    kind.Kind.As<TWireKind>(),
                    kind.Row.Title,
                    kind.Row.Summary,
                    kind.Row.Source,
                    kind.Row.SourceUrl.AbsoluteUri,
                    kind.Row.Order.As<TWireOrder>(),
                    kind.Count,
                    kind.NotCheckedBecause)),
            ],
            [.. report.Risks.Select(riskOf)]);

    public static RiskReportResult<TKind, TOrder, TRisk> WithRisksOf<TKind, TOrder, TRisk>(
        this RiskReportResult<TKind, TOrder, TRisk> report, TKind added, IReadOnlyList<TRisk> found, string? notCheckedBecause, Func<TRisk, TKind> kindOf)
        where TKind : struct, Enum
        where TOrder : struct, Enum
    {
        Dictionary<TKind, int> rank = report.Kinds.Select((kind, place) => (kind.Kind, Place: place)).ToDictionary(kind => kind.Kind, kind => kind.Place);
        return report with
        {
            Kinds = [.. report.Kinds.Select(kind => kind.Kind.Equals(added) ? kind with { Count = found.Count, NotCheckedBecause = notCheckedBecause } : kind)],
            Risks = [.. report.Risks.Concat(found).OrderBy(risk => rank[kindOf(risk)])],
        };
    }

    public static ILookup<TConcerned, int> IndexesBy<TListed, TConcerned>(IReadOnlyList<TListed> listed, Func<TListed, IReadOnlyList<TConcerned>> concernedBy) =>
        listed
            .SelectMany((entry, index) => concernedBy(entry).Select(concerned => (Concerned: concerned, Index: index)))
            .ToLookup(entry => entry.Concerned, entry => entry.Index);

    public static NearestStationDocument? NearestStationOf(NearestStation? station) =>
        station is { } nearest ? new NearestStationDocument(nearest.Name, Math.Round(nearest.Metres, MetreDecimals)) : null;

    public static DesignRiskNumberDocument NumberOf(DesignRiskNumber number)
    {
        ArgumentNullException.ThrowIfNull(number);
        return number switch
        {
            { PerMinute: { } rate } => new DesignRiskNumberDocument(number.Name, rate.ToDouble(), "m³/min"),
            { Count: { } count } => new DesignRiskNumberDocument(number.Name, count, null),
            { Metres: { } metres } => new DesignRiskNumberDocument(number.Name, Math.Round(metres, MetreDecimals), "m"),
            { Percent: { } percent } => new DesignRiskNumberDocument(number.Name, Math.Round(percent, PercentDecimals), "%"),
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, "A number without a value."),
        };
    }
}
