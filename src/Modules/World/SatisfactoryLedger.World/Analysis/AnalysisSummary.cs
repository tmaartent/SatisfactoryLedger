namespace SatisfactoryLedger.World.Analysis;

internal sealed record AnalysisSummary(int Machines, int Running, int Starved, int OutputBlocked, int NoRecipe);