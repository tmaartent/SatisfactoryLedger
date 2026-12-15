namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record CurvePointDocument(PositionDocument Location, PositionDocument ArriveTangent, PositionDocument LeaveTangent);
