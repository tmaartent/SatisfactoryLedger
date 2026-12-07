namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TraceResponse(string Building, string? Recipe, int Machines, int Traced, IReadOnlyList<TraceStartResponse> Starts);
