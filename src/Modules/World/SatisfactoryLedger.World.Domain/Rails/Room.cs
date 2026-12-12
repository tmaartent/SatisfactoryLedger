namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed record Room(Signal Signal, PointInMetres Place, IReadOnlyList<Track> Tracks, double Metres, int LastStep, Block? Ahead);
