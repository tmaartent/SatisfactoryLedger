namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Block(IReadOnlyList<Track> Tracks, bool IsPathBlock);
