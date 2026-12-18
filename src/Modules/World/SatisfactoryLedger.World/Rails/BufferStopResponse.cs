namespace SatisfactoryLedger.World.Rails;

internal sealed record BufferStopResponse(string Id, string Track, TrackPosition At, TrackPosition Towards);
