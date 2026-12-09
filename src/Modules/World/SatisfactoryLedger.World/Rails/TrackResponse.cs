namespace SatisfactoryLedger.World.Rails;

internal sealed record TrackResponse(string Id, int RailNetwork, int Block, bool PathBlock, double LengthMetres, IReadOnlyList<TrackCurvePoint> Curve);
