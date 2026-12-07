namespace SatisfactoryLedger.World.Analysis;

internal sealed record PipeFlowFinding(string Id, IReadOnlyDictionary<string, double> PerMinute, bool OfNetwork, double? Capacity);
