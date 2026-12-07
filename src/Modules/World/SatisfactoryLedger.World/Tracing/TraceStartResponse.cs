using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Tracing;

internal sealed record TraceStartResponse(
    TraceCause Cause,
    string Item,
    IReadOnlyList<TraceGroupResponse> At,
    IReadOnlyList<TraceStepResponse> Path,
    double PerMinute,
    IReadOnlyList<TraceGroupResponse> Others,
    IReadOnlyDictionary<string, double> ShortOf,
    MoreCapacity? MoreCapacity);
