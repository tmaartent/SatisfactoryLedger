namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class RailRiskKindRanking<TKind, TOrder>
    where TKind : struct, Enum
    where TOrder : struct, Enum
{
    private readonly List<TKind> inOrder;

    private readonly Dictionary<TKind, int> rank;

    public RailRiskKindRanking(Func<TKind, RailRiskKindRow<TOrder>> rowOf)
    {
        ArgumentNullException.ThrowIfNull(rowOf);
        inOrder = [.. Enum.GetValues<TKind>().OrderBy(kind => rowOf(kind).Order).ThenBy(kind => kind)];
        rank = inOrder.Select((kind, place) => (Kind: kind, Place: place)).ToDictionary(entry => entry.Kind, entry => entry.Place);
    }

    public RailRiskReport<TKind, TRisk> Checked<TRisk>(IEnumerable<TRisk> risks, IComparer<TRisk>? withinAKind = null)
        where TRisk : IRailRisk<TKind>
    {
        IOrderedEnumerable<TRisk> byKind = risks.OrderBy(risk => rank[risk.Kind]);
        List<TRisk> ranked = [.. withinAKind is null ? byKind : byKind.ThenBy(risk => risk, withinAKind)];
        Dictionary<TKind, int> countOf = ranked.CountBy(risk => risk.Kind).ToDictionary();
        return new RailRiskReport<TKind, TRisk>(
            NotCheckedBecause: null,
            [.. inOrder.Select(kind => new RailRiskKindCount<TKind>(kind, countOf.GetValueOrDefault(kind)))],
            ranked);
    }

    public RailRiskReport<TKind, TRisk> NotChecked<TRisk>(string because)
        where TRisk : IRailRisk<TKind> =>
        new(because, [.. inOrder.Select(kind => new RailRiskKindCount<TKind>(kind, 0))], []);
}
