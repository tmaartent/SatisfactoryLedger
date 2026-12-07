namespace SatisfactoryLedger.World.Factories;

internal sealed record ConnectionSummary(BuildableReference Inside, BuildableReference? Outside, IReadOnlyList<string> Items);
