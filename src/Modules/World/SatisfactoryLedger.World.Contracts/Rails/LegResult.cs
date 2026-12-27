namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record LegResult(StopResult From, StopResult To, IReadOnlyList<string> Tracks, IReadOnlyList<int> Blocks, double LengthMetres, LegProblem? Problem);
