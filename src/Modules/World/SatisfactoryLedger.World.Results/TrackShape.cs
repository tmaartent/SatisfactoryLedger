using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record TrackShape(string Id, int RailNetwork, bool Unused, double LengthMetres, IReadOnlyList<CurvePointResult> Curve);
