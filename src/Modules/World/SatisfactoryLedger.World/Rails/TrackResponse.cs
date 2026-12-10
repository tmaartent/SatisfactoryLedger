namespace SatisfactoryLedger.World.Rails;

internal sealed record TrackResponse(string Id, int RailNetwork, int Block, int BlockColour, bool PathBlock, double LengthMetres, IReadOnlyList<TrackCurvePoint> Curve);
