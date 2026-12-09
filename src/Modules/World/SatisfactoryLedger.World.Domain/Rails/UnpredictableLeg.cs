namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record UnpredictableLeg(TrainStation? From, TrainStation? To, LegProblem Why);
