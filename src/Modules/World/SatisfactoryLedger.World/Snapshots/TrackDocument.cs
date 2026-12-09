namespace SatisfactoryLedger.World.Snapshots;

internal sealed record TrackDocument(string Id, IReadOnlyList<CurvePointDocument> Curve);
