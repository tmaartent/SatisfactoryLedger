using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class LayoutRisks(string name, Func<string, CancellationToken, Task<WorkedOut<LayoutRisksResponse>>> readAsync) : IDesignRiskFamily
{
    public string Name => name;

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await readAsync(snapshotId, cancellationToken)).Map(Of);

    private FamilyRisks Of(LayoutRisksResponse layout) =>
        FamilyRisks.Of(layout.Kinds, layout.NotCheckedBecause, layout.Risks, risk => risk.Kind, AnswerOf);

    private DesignRiskAnswer AnswerOf(LayoutRiskResponse risk, RiskKindResponse kind)
    {
        string place = risk.Station is { } itself ? $" at {Wording.Station(itself)}" : Wording.Place(risk.NearestStation, risk.Position);
        IEnumerable<string> stations = new[] { risk.Station, risk.NearestStation?.Name }.OfType<string>().Select(Wording.Station);
        IEnumerable<string> trains = (risk.Trains ?? []).Select(Wording.Train);
        return DesignRiskAnswer.Of(Name, kind, kind.Title + place, [.. stations, .. trains], risk.Position, risk.Numbers, risk.Unused);
    }
}
