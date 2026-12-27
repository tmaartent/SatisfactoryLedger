using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record TrainAnswer(
    string Name,
    int Locomotives,
    int FreightWagons,
    double LengthMetres,
    bool TwoHeaded,
    IReadOnlyList<string> Stops,
    IReadOnlyList<LegAnswer> Legs,
    IReadOnlyList<LegItCannotDrive>? CannotDrive,
    IReadOnlyList<DesignRiskAnswer> Risks)
{
    public static TrainAnswer Of(TrainResponse train, IReadOnlyList<DesignRiskAnswer> risks)
    {
        List<LegItCannotDrive> cannotDrive =
        [
            .. train.Legs.Where(leg => leg.ProblemText is not null).Select(leg => new LegItCannotDrive(NameOf(leg.From), NameOf(leg.To), leg.ProblemText!)),
            .. train.UnpredictableLegs.Select(leg => new LegItCannotDrive(NameOf(leg.From), NameOf(leg.To), leg.WhyText)),
        ];
        return new TrainAnswer(
            Wording.Train(train.Name),
            train.Cars.Count(car => car.Kind == "locomotive"),
            train.Cars.Count(car => car.Kind == "freightWagon"),
            train.Length,
            train.TwoHeaded,
            [.. train.Stops.Select(stop => NameOf(stop.TrainStation))],
            [.. train.Legs.Where(leg => leg.ProblemText is null).Select(leg => new LegAnswer(NameOf(leg.From), NameOf(leg.To), leg.LengthMetres))],
            cannotDrive.Count == 0 ? null : cannotDrive,
            risks);
    }

    private static string NameOf(StopResponse? stop) => stop is null ? "a train station that is gone" : Wording.Station(stop.Name);
}
