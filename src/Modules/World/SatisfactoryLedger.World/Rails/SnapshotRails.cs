using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Rails;

internal static class SnapshotRails
{
    private const double CentimetresPerMetre = 100;

    private const int DecimalsOfACentimetre = 2;

    public static RailsResponse For(SnapshotDocument snapshot)
    {
        if (snapshot.Rails is not { } rails)
        {
            return new RailsResponse(HoldsRails: false, []);
        }

        RailLayout layout = LayoutOf(rails);
        Dictionary<BuildableId, int> networkOf = layout.Networks
            .SelectMany((network, number) => network.Tracks.Select(track => (track.Id, number)))
            .ToDictionary(entry => entry.Id, entry => entry.number);

        return new RailsResponse(
            HoldsRails: true,
            [
                .. layout.Tracks.Select(track => new TrackResponse(
                    track.Id.Id,
                    networkOf[track.Id],
                    Math.Round(track.LengthMetres, DecimalsOfACentimetre),
                    [.. track.Curve.Select(point => new TrackCurvePoint(Answered(point.Location), Answered(point.ArriveTangent), Answered(point.LeaveTangent)))])),
            ]);
    }

    private static RailLayout LayoutOf(RailsDocument rails) => new(
        [
            .. rails.Tracks.Select(track => new Track(
                BuildableId.Of(track.Id),
                [.. track.Curve.Select(point => new CurvePoint(Metres(point.Location), Metres(point.ArriveTangent), Metres(point.LeaveTangent)))])),
        ],
        [
            .. rails.Joins.Select(join => new TrackJoin(
                new TrackEnd(BuildableId.Of(join.A.Track), join.A.Index),
                new TrackEnd(BuildableId.Of(join.B.Track), join.B.Index))),
        ]);

    private static PointInMetres Metres(PositionDocument position) =>
        new(position.X / CentimetresPerMetre, position.Y / CentimetresPerMetre, position.Z / CentimetresPerMetre);

    private static TrackPosition Answered(PointInMetres point) => new(
        Math.Round(point.X, DecimalsOfACentimetre),
        Math.Round(point.Y, DecimalsOfACentimetre),
        Math.Round(point.Z, DecimalsOfACentimetre));
}
