namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record CouldBringDocument(IReadOnlyDictionary<string, double> PerMinute, CouldBringUnreliable? Unreliable = null);
