namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainRiskReport(
    IReadOnlyList<TrainRisk> Risks,
    IReadOnlyDictionary<TrainRiskKind, string> NotChecked)
{
    public static TrainRiskReport WithoutRails { get; } = NotCheckedBecause(RailDesignRiskKinds.NotCheckedWithoutRails);

    public static TrainRiskReport WithoutTrains { get; } = NotCheckedBecause(TrainRiskKinds.NotCheckedWithoutTrains);

    public IEnumerable<TrainRisk> Of(Train train) => Risks.Where(risk => risk.Trains.Contains(train.Id));

    private static TrainRiskReport NotCheckedBecause(string reason) =>
        new([], Enum.GetValues<TrainRiskKind>().ToDictionary(kind => kind, _ => reason));
}
