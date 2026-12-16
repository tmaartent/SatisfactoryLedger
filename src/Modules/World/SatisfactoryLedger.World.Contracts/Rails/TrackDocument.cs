namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrackDocument(string Id, IReadOnlyList<CurvePointDocument> Curve);
