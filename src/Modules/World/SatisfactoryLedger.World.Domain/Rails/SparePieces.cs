namespace SatisfactoryLedger.World.Domain.Rails;

internal static class SparePieces
{
    private const double LyingOnATrackWithinMetres = 2;

    public static HashSet<BuildableId> Of(IReadOnlyCollection<Track> tracks, IReadOnlyCollection<TrackJoin> joins, IReadOnlyCollection<BufferStop> bufferStops)
    {
        HashSet<TrackEnd> closed = [.. joins.SelectMany(join => new[] { join.A, join.B }), .. bufferStops.Select(stop => stop.End)];
        return [.. tracks.Where(track => TrackEnd.BothOf(track.Id).Any(end => !closed.Contains(end)) && LiesOnAnotherTrack(tracks, track)).Select(track => track.Id)];
    }

    private static bool LiesOnAnotherTrack(IReadOnlyCollection<Track> tracks, Track track)
    {
        IReadOnlyList<PointInMetres> line = track.Polyline();
        List<List<(PointInMetres From, PointInMetres To)>> near =
        [
            .. tracks
                .Where(other => other.Id != track.Id)
                .Select(other => other.Polyline().Zip(other.Polyline().Skip(1)).ToList())
                .Where(pieces => pieces.Any(piece => line[0].DistanceToSegment(piece.First, piece.Second) <= track.LengthMetres + LyingOnATrackWithinMetres)),
        ];
        return near.Count > 0 && line.All(point => near.Any(pieces => pieces.Any(piece => point.DistanceToSegment(piece.From, piece.To) <= LyingOnATrackWithinMetres)));
    }
}
