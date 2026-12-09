namespace SatisfactoryLedger.World.Rails;

internal sealed record TrackResponse(string Id, int RailNetwork, double LengthMetres, IReadOnlyList<TrackCurvePoint> Curve);
