using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record SignalResponse(string Id, SignalKind Kind, bool TwoWay, TrackPosition At, TrackPosition Towards);
