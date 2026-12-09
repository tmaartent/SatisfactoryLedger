namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Switch(TrackEnd End, IReadOnlyList<TrackEnd> Branches);
