using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class TrainRisks(LedgerClient ledger) : IDesignRiskFamily
{
    private const string Family = "train";

    public string Name => Family;

    public static FamilyRisks Of(RailsResponse rails, IEnumerable<TrainRiskResponse> of)
    {
        Dictionary<string, string> nameOf = rails.Trains.ToDictionary(train => train.Id, train => train.Name);
        Dictionary<string, RiskKindResponse> kindOf = rails.TrainRiskKinds.ToDictionary(kind => kind.Kind);
        List<DesignRiskAnswer> risks =
        [
            .. of
                .DistinctBy(risk => (risk.Kind, risk.SitsAt, string.Join('\n', risk.Trains), risk.From?.Station, risk.To?.Station))
                .Select(risk => AnswerOf(risk, kindOf[risk.Kind], train => nameOf.GetValueOrDefault(train, train))),
        ];
        return new FamilyRisks(rails.TrainRiskKinds, rails.TrainRisksNotCheckedBecause, risks);
    }

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await ledger.GetRailsAsync(snapshotId, cancellationToken)).Map(rails => Of(rails, rails.Trains.SelectMany(train => train.Risks)));

    private static DesignRiskAnswer AnswerOf(TrainRiskResponse risk, RiskKindResponse kind, Func<string, string> nameOf)
    {
        List<string> trains = [.. risk.Trains.Except(risk.HeldUp).Select(nameOf)];
        List<string> heldUp = [.. risk.HeldUp.Select(nameOf)];
        string where = Wording.List(trains)
            + (risk.From, risk.To) switch
            {
                ({ } from, { } to) => $", between {from.Name} and {to.Name}",
                (null, { } to) => $", at {to.Name}",
                ({ } from, null) => $", from {from.Name}",
                _ => "",
            }
            + (heldUp.Count > 0 ? $", holding up {Wording.List(heldUp)}" : "");
        string[] stations = [.. new[] { risk.From?.Name, risk.To?.Name }.OfType<string>()];
        return DesignRiskAnswer.Of(Family, kind, where, [.. trains, .. heldUp, .. stations], risk.Position, risk.Numbers);
    }
}
