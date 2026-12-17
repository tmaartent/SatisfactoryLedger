using SatisfactoryLedger.World.Rails;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapTrack(string Id, int RailNetwork, bool Unused, double LengthMetres, IReadOnlyList<TrackCurvePoint> Curve);
