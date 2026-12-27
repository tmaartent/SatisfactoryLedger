using System.Text.Json;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed record FamilyRisks
{
    private FamilyRisks(IReadOnlyList<RiskKindResponse> kinds, string? notCheckedBecause, IReadOnlyList<DesignRiskAnswer> worstFirst)
    {
        Kinds = kinds;
        NotCheckedBecause = notCheckedBecause;
        WorstFirst = worstFirst;
    }

    public IReadOnlyList<RiskKindResponse> Kinds { get; }

    public string? NotCheckedBecause { get; }

    public IReadOnlyList<DesignRiskAnswer> WorstFirst { get; }

    public static IEnumerable<TRisk> EachOnce<TRisk>(IEnumerable<TRisk> risks) => risks.DistinctBy(risk => JsonSerializer.Serialize(risk));

    public RisksNotChecked? NotChecked(string? kind) => RisksNotChecked.Of(Kinds.Where(candidate => kind is null || candidate.Kind == kind), NotCheckedBecause);

    public static FamilyRisks Of<TRisk>(
        IReadOnlyList<RiskKindResponse> kinds,
        string? notCheckedBecause,
        IEnumerable<TRisk> risks,
        Func<TRisk, string> kindOf,
        Func<TRisk, RiskKindResponse, DesignRiskAnswer> answerOf)
    {
        Dictionary<string, int> rank = kinds.Select((kind, place) => (kind.Kind, place)).ToDictionary(entry => entry.Kind, entry => entry.place);
        return new FamilyRisks(
            kinds,
            notCheckedBecause,
            [.. risks.Select(risk => (Risk: risk, Rank: rank[kindOf(risk)])).OrderBy(ranked => ranked.Rank).Select(ranked => answerOf(ranked.Risk, kinds[ranked.Rank]))]);
    }
}
