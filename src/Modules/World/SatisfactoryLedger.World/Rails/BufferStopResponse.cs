namespace SatisfactoryLedger.World.Rails;

internal sealed record BufferStopResponse(string Id, TrackPosition At, TrackPosition Towards);
