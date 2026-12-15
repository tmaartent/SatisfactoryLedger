namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record SignalDocument(string Id, SignalKind Kind, IReadOnlyList<TrackEndDocument> Guarded, IReadOnlyList<TrackEndDocument> Observed, bool TwoWay, PositionDocument? At);
