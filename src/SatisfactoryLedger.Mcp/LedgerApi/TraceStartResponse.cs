namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TraceStartResponse(
    string Cause,
    string Item,
    IReadOnlyList<TraceGroupResponse> At,
    IReadOnlyList<TraceStepResponse> Path,
    double PerMinute,
    IReadOnlyList<TraceGroupResponse> Others,
    IReadOnlyDictionary<string, double> ShortOf,
    MoreCapacityResponse? MoreCapacity);
