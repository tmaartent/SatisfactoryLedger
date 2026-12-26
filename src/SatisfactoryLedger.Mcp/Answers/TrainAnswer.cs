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
    public static TrainAnswer Of(TrainResponse train, IReadOnlyList<DesignRiskAnswer> risks) => new(
        train.Name,
        train.Cars.Count(car => car.Kind == "locomotive"),
        train.Cars.Count(car => car.Kind == "freightWagon"),
        train.Length,
        train.TwoHeaded,
        [.. train.Stops.Select(stop => NameOf(stop.TrainStation))],
        [.. train.Legs.Select(leg => new LegAnswer(NameOf(leg.From), NameOf(leg.To), leg.LengthMetres))],
        train.UnpredictableLegs.Count == 0
            ? null
            : [.. train.UnpredictableLegs.Select(leg => new LegItCannotDrive(NameOf(leg.From), NameOf(leg.To), WhyOf(leg.Why)))],
        risks);

    private static string NameOf(StopResponse? stop) => stop is null ? "a train station that is gone" : Wording.Station(stop.Name);

    private static string WhyOf(string why) => why switch
    {
        "equalRoutes" => "unpredictable: two routes of equal length",
        "noWay" => "no path",
        "noTrainStation" => "the train station is gone",
        _ => why,
    };
}
