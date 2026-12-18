using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record CurvePointShape(PointResult Location, PointResult ArriveTangent, PointResult LeaveTangent);
