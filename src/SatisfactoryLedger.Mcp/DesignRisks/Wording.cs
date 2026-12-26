using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal static class Wording
{
    public static string List(IReadOnlyList<string> names, string conjunction = "and") => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => string.Join(", ", names.Take(names.Count - 1)) + $" {conjunction} " + names[^1],
    };

    public static string Place(NearestStationResponse? nearest, DesignRiskPosition? position) => (nearest, position) switch
    {
        ({ } station, _) when Whole(station.Metres) == 0 => $" at {station.Name}",
        ({ } station, _) => $" {Whole(station.Metres)} m from {station.Name}",
        (null, { } at) => $" at x {Whole(at.X)} m, y {Whole(at.Y)} m, z {Whole(at.Z)} m",
        _ => "",
    };

    private static int Whole(double metres) => (int)Math.Round(metres);
}
