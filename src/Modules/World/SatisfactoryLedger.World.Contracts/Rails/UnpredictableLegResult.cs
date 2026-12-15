namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record UnpredictableLegResult(StopResult? From, StopResult? To, LegProblem Why);
