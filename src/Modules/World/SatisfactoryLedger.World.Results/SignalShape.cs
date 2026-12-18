using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record SignalShape(string Id, SignalKind Kind, bool TwoWay, PointResult At, PointResult Towards);
