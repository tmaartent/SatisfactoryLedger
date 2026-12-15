namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrackResult(string Id, int RailNetwork, int Block, int BlockColour, bool PathBlock, double LengthMetres, IReadOnlyList<CurvePointResult> Curve);
