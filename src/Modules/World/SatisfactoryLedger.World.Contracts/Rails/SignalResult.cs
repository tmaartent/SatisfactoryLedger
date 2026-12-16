namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record SignalResult(string Id, SignalKind Kind, bool TwoWay, PointResult At, PointResult Towards);
