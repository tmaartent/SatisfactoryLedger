using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class RailDesignRisks(LedgerClient ledger) : IDesignRiskFamily
{
    public string Name => "rail";

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await ledger.GetRailDesignRisksAsync(snapshotId, cancellationToken)).Map(Of);

    private FamilyRisks Of(LayoutRisksResponse rails)
    {
        Dictionary<string, RiskKindResponse> kindOf = rails.Kinds.ToDictionary(kind => kind.Kind);
        return new FamilyRisks(rails.Kinds, rails.NotCheckedBecause, [.. rails.Risks.Select(risk => AnswerOf(risk, kindOf[risk.Kind]))]);
    }

    private DesignRiskAnswer AnswerOf(LayoutRiskResponse risk, RiskKindResponse kind)
    {
        string[] station = risk.NearestStation is { } nearest ? [nearest.Name] : [];
        return DesignRiskAnswer.Of(
            Name, kind, kind.Title + Wording.Place(risk.NearestStation, risk.Position), [.. station, .. risk.Trains ?? []], risk.Position, risk.Numbers, risk.Unused);
    }
}
