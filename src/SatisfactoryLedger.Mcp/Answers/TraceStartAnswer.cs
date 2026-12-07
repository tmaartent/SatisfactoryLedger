namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record TraceStartAnswer(
    string Cause,
    string CauseTerm,
    string Item,
    IReadOnlyList<BuildingsAnswer> At,
    IReadOnlyList<TraceStepAnswer> Path,
    double PerMinute,
    IReadOnlyList<BuildingsAnswer>? Others,
    IReadOnlyDictionary<string, int>? ShortOf,
    MoreCapacityAnswer? MoreCapacity);
