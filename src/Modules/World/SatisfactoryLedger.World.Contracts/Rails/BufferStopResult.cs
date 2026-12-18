namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record BufferStopResult(string Id, string Track, PointResult At, PointResult Towards);
