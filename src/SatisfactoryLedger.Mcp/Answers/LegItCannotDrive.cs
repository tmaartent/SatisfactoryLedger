namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record LegItCannotDrive(string From, string To, string Why)
{
    public static LegItCannotDrive Of(string from, string to, string problem) => new(from, to, problem switch
    {
        "equalRoutes" or "tie" => "unpredictable: two routes of equal length",
        "noWay" => "no path",
        "noTrainStation" => "the train station is gone",
        "stationUnreachableWithSignals" => "station unreachable with signals: there is a way, but the signals don't let the train take it",
        "invalidLocomotivePlacement" => "invalid locomotive placement: the train can't drive itself",
        _ => problem,
    });
}
