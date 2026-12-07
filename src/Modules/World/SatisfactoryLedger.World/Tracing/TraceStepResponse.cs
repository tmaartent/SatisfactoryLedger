namespace SatisfactoryLedger.World.Tracing;

internal sealed record TraceStepResponse(IReadOnlyList<TraceGroupResponse> Machines, string Item, double PerMinute);
