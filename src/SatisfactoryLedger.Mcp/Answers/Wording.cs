using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal static class Wording
{
    public static string List(IReadOnlyList<string> names, string conjunction = "and") => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => string.Join(", ", names.Take(names.Count - 1)) + $" {conjunction} " + names[^1],
    };

    public static string Counted(IEnumerable<string> names) =>
        List([.. names.CountBy(name => name).OrderByDescending(name => name.Value).Select(name => name.Value == 1 ? name.Key : $"{name.Key} ×{name.Value}")]);

    public static string Station(string name) => Named(name, "station");

    public static string TruckStop(string? name) => name is null ? "a stop without a truck station" : Station(name);

    public static string Train(string name) => Named(name, "train");

    public static string Vehicle(string name) => Named(name, "vehicle");

    public static string DronePort(string name) => Named(name, "port");

    public static string Place(NearestStationResponse? nearest, DesignRiskPosition? position) => (nearest, position) switch
    {
        ({ } station, _) when Whole(station.Metres) == 0 => $" at {Station(station.Name)}",
        ({ } station, _) => $" {Whole(station.Metres)} m from {Station(station.Name)}",
        (null, { } at) => $" at x {Whole(at.X)} m, y {Whole(at.Y)} m, z {Whole(at.Z)} m",
        _ => "",
    };

    public static string Sentence(string words) => words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];

    private static string Named(string name, string what) => string.IsNullOrWhiteSpace(name) ? $"a {what} without a name" : name;

    private static int Whole(double metres) => (int)Math.Round(metres);
}
