namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record DesignRiskAnswer(
    string Family,
    string Kind,
    string Title,
    string Order,
    string Where,
    IReadOnlyList<string> Names,
    Metres? PositionMetres,
    IReadOnlyList<RiskNumber> Numbers,
    bool? Unused = null);
