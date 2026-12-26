using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class LayoutRisks(string name, Func<string, CancellationToken, Task<WorkedOut<LayoutRisksResponse>>> readAsync) : IDesignRiskFamily
{
    public string Name => name;

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await readAsync(snapshotId, cancellationToken)).Map(Of);

    private FamilyRisks Of(LayoutRisksResponse layout)
    {
        Dictionary<string, RiskKindResponse> kindOf = layout.Kinds.ToDictionary(kind => kind.Kind);
        return new FamilyRisks(layout.Kinds, layout.NotCheckedBecause, [.. layout.Risks.Select(risk => AnswerOf(risk, kindOf[risk.Kind]))]);
    }

    private DesignRiskAnswer AnswerOf(LayoutRiskResponse risk, RiskKindResponse kind)
    {
        string place = risk.Station is { } itself ? $" at {Wording.Station(itself)}" : Wording.Place(risk.NearestStation, risk.Position);
        string[] stations = [.. new[] { risk.Station, risk.NearestStation?.Name }.OfType<string>()];
        return DesignRiskAnswer.Of(Name, kind, kind.Title + place, [.. stations, .. risk.Trains ?? []], risk.Position, risk.Numbers, risk.Unused);
    }
}
