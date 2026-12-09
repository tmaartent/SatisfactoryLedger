using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record RailsDocument(IReadOnlyList<TrackDocument> Tracks, IReadOnlyList<TrackJoinDocument> Joins, IReadOnlyList<SignalDocument>? Signals = null)
{
    public static RailsDocument From(SavedRails rails) => new(
        [.. rails.Tracks.Select(track => new TrackDocument(track.Id.Id, [.. track.Curve.Select(CurvePointDocument.From)]))],
        [.. rails.Joins.Select(join => new TrackJoinDocument(EndOf(join.A), EndOf(join.B)))],
        [.. rails.Signals.Select(signal => new SignalDocument(signal.Id.Id, signal.Kind, [.. signal.Guarded.Select(EndOf)], [.. signal.Observed.Select(EndOf)], signal.IsTwoWay))]);

    private static TrackEndDocument EndOf(TrackEnd end) => new(end.Track.Id, end.Index);
}
