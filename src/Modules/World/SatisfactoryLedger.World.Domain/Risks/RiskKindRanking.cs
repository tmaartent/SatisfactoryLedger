namespace SatisfactoryLedger.World.Domain.Risks;

public sealed class RiskKindRanking<TKind, TOrder>
    where TKind : struct, Enum
    where TOrder : struct, Enum
{
    private readonly List<TKind> inOrder;

    private readonly Dictionary<TKind, int> rank;

    public RiskKindRanking(Func<TKind, RiskKindRow<TOrder>> rowOf)
    {
        ArgumentNullException.ThrowIfNull(rowOf);
        inOrder = [.. Enum.GetValues<TKind>().OrderBy(kind => rowOf(kind).Order).ThenBy(kind => kind)];
        rank = inOrder.Select((kind, place) => (Kind: kind, Place: place)).ToDictionary(entry => entry.Kind, entry => entry.Place);
    }

    public RiskReport<TKind, TRisk> Checked<TRisk>(
        IEnumerable<TRisk> risks, IComparer<TRisk>? withinAKind = null, IReadOnlyDictionary<TKind, string>? notChecked = null)
        where TRisk : IRisk<TKind>
    {
        IOrderedEnumerable<TRisk> byKind = risks.OrderBy(risk => rank[risk.Kind]);
        List<TRisk> ranked = [.. withinAKind is null ? byKind : byKind.ThenBy(risk => risk, withinAKind)];
        Dictionary<TKind, int> countOf = ranked.CountBy(risk => risk.Kind).ToDictionary();
        return new RiskReport<TKind, TRisk>(
            NotCheckedBecause: null,
            [.. inOrder.Select(kind => new RiskKindCount<TKind>(kind, countOf.GetValueOrDefault(kind), notChecked?.GetValueOrDefault(kind)))],
            ranked);
    }

    public RiskReport<TKind, TRisk> NotChecked<TRisk>(string because)
        where TRisk : IRisk<TKind> =>
        new(because, [.. inOrder.Select(kind => new RiskKindCount<TKind>(kind, 0))], []);
}
