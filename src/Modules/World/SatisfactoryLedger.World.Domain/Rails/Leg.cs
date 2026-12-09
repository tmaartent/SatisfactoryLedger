namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Leg(TrainStation From, TrainStation To, IReadOnlyList<Track> Tracks, IReadOnlyList<Block> Blocks);
