namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record WorkedOut<TResult>(TimeSpan Duration, TResult Result);
