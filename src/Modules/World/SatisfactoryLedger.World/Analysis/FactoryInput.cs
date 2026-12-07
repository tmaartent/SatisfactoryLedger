namespace SatisfactoryLedger.World.Analysis;

internal sealed record FactoryInput(string Item, double Now, double AtFullSpeed, double Short, IReadOnlyList<InputSource> Sources);
