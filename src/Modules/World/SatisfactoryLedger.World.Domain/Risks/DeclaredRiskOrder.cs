namespace SatisfactoryLedger.World.Domain.Risks;

public static class DeclaredRiskOrder
{
    public static RiskReport<TKind, TRisk> Checked<TKind, TRisk>(
        IReadOnlyList<TRisk> risks, IReadOnlyDictionary<TKind, string>? notChecked = null)
        where TKind : struct, Enum
        where TRisk : IRisk<TKind> =>
        Counted(Enum.GetValues<TKind>(), risks, notChecked);

    internal static RiskReport<TKind, TRisk> Counted<TKind, TRisk>(
        IEnumerable<TKind> kindsInOrder, IReadOnlyList<TRisk> risks, IReadOnlyDictionary<TKind, string>? notChecked)
        where TKind : struct, Enum
        where TRisk : IRisk<TKind>
    {
        Dictionary<TKind, int> countOf = risks.CountBy(risk => risk.Kind).ToDictionary();
        return new RiskReport<TKind, TRisk>(
            NotCheckedBecause: null,
            [.. kindsInOrder.Select(kind => new RiskKindCount<TKind>(kind, countOf.GetValueOrDefault(kind), notChecked?.GetValueOrDefault(kind)))],
            risks);
    }
}
