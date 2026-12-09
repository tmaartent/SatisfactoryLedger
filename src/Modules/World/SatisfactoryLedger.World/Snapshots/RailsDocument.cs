using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record RailsDocument(IReadOnlyList<TrackDocument> Tracks, IReadOnlyList<TrackJoinDocument> Joins)
{
    public static RailsDocument From(SavedRails rails) => new(
        [.. rails.Tracks.Select(track => new TrackDocument(track.Id.Id, [.. track.Curve.Select(CurvePointDocument.From)]))],
        [.. rails.Joins.Select(join => new TrackJoinDocument(
            new TrackEndDocument(join.A.Track.Id, join.A.Index),
            new TrackEndDocument(join.B.Track.Id, join.B.Index)))]);
}
