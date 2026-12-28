using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class TrainRisks(LedgerClient ledger) : IDesignRiskFamily
{
    private const string Family = "train";

    public string Name => Family;

    public static FamilyRisks Of(RailsResponse rails, IEnumerable<int> of)
    {
        Dictionary<string, string> nameOf = rails.Trains.ToDictionary(train => train.Id, train => Wording.Train(train.Name));
        return FamilyRisks.Of(
            rails.TrainRiskKinds,
            rails.TrainRisksNotCheckedBecause,
            of.Order(),
            index => rails.TrainRisks[index].Kind,
            (index, kind) => AnswerOf(rails.TrainRisks[index], kind, train => nameOf[train]));
    }

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await ledger.GetRailsAsync(snapshotId, cancellationToken)).Map(rails => Of(rails, Enumerable.Range(0, rails.TrainRisks.Count)));

    private static DesignRiskAnswer AnswerOf(TrainRiskResponse risk, RiskKindResponse kind, Func<string, string> nameOf)
    {
        List<string> trains = [.. risk.Trains.Except(risk.HeldUp).Select(nameOf)];
        List<string> heldUp = [.. risk.HeldUp.Select(nameOf)];
        string where = Wording.Sentence(Wording.Counted(trains))
            + (risk.From, risk.To) switch
            {
                ({ } from, { } to) => $", between {Wording.Station(from.Name)} and {Wording.Station(to.Name)}",
                (null, { } to) => $", at {Wording.Station(to.Name)}",
                ({ } from, null) => $", from {Wording.Station(from.Name)}",
                _ => "",
            }
            + (heldUp.Count > 0 ? $", holding up {Wording.Counted(heldUp)}" : "");
        IEnumerable<string> stations = new[] { risk.From?.Name, risk.To?.Name }.OfType<string>().Select(Wording.Station);
        return DesignRiskAnswer.Of(Family, kind, where, [.. trains, .. heldUp, .. stations], risk.Position, risk.Numbers);
    }
}
