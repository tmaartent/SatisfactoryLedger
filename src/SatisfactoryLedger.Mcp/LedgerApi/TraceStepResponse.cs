namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TraceStepResponse(IReadOnlyList<TraceGroupResponse> Machines, string Item, double PerMinute);
