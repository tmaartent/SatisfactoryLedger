using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record SignalDocument(string Id, SignalKind Kind, IReadOnlyList<TrackEndDocument> Guarded, IReadOnlyList<TrackEndDocument> Observed, bool TwoWay, PositionDocument? At = null);
