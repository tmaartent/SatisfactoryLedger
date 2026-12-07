namespace SatisfactoryLedger.World.Tracing;

internal sealed record TraceResponse(string Building, string? Recipe, int Machines, int Traced, IReadOnlyList<TraceStartResponse> Starts);
