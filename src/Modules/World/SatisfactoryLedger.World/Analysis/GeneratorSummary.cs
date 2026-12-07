namespace SatisfactoryLedger.World.Analysis;

internal sealed record GeneratorSummary(int Generators, int Running, int Starved, int OutputBlocked, int FuelUnknown);
