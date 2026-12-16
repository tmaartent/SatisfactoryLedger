namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RunOfTrack(IReadOnlyList<Track> Tracks, IReadOnlyList<SignalPoint> Points);
