using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record BufferStopShape(string Id, string Track, PointResult At, PointResult Towards);
