using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Tracing;

/// <summary>
/// Where a shortage or blockage starts (decided 2026-11-20): why, of which item, at which buildables, the steps that
/// lead there, and what those buildables make, offer, carry or take of it per minute. <see cref="Others"/>: who else
/// takes it (taken by others) or sends it (supplied by others). <see cref="ShortOf"/>: what starved consumers lack.
/// <see cref="CannotLeave"/>: the blocked producers' other outputs that can't all leave, with the share that can.
/// <see cref="MoreCapacity"/>: what a bottleneck needs to carry what's offered to it (decided 2026-11-22).
/// </summary>
internal sealed record TraceStartResponse(
    TraceCause Cause,
    string Item,
    IReadOnlyList<TraceGroupResponse> At,
    IReadOnlyList<TraceStepResponse> Path,
    double PerMinute,
    IReadOnlyList<TraceGroupResponse> Others,
    IReadOnlyDictionary<string, double> ShortOf,
    IReadOnlyDictionary<string, double> CannotLeave,
    MoreCapacity? MoreCapacity);
