namespace SatisfactoryLedger.Mcp.DesignRisks;

internal static class Wording
{
    public static string List(IReadOnlyList<string> names, string conjunction = "and") => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => string.Join(", ", names.Take(names.Count - 1)) + $" {conjunction} " + names[^1],
    };
}
