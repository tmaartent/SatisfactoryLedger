using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRiskAnswer(
    string Family,
    string Kind,
    string Title,
    string? Order,
    string Where,
    IReadOnlyList<string> Names,
    Metres? PositionMetres,
    IReadOnlyList<RiskNumber> Numbers,
    bool? Unused = null)
{
    public static DesignRiskAnswer Of(
        string family,
        RiskKindResponse kind,
        string where,
        IEnumerable<string> names,
        DesignRiskPosition? position,
        IEnumerable<DesignRiskNumber> numbers,
        bool unused = false) =>
        new(
            family,
            kind.Kind,
            kind.Title,
            kind.Order,
            where,
            [.. names.Where(name => !string.IsNullOrWhiteSpace(name)).Distinct()],
            position is { } at ? new Metres(at.X, at.Y, at.Z) : null,
            [.. numbers.Select(number => new RiskNumber(number.Name, number.Value, number.Unit))],
            unused ? true : null);
}
