namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailNetwork(IReadOnlyList<Track> Tracks, IReadOnlyList<Block> Blocks, IReadOnlyList<TrainStation> Stations);
