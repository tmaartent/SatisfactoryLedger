using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Snapshots;

internal static class SavedRailLayout
{
    private const int DecimalsOfACentimetreFraction = 2;

    public static Wire.RailLayoutDocument From(SavedRails rails)
    {
        ArgumentNullException.ThrowIfNull(rails);
        return new(
            [.. rails.Tracks.Select(track => new Wire.TrackDocument(track.Id.Id, [.. track.Curve.Select(CurvePointOf)]))],
            [.. rails.Joins.Select(join => new Wire.TrackJoinDocument(EndOf(join.A), EndOf(join.B)))],
            [.. rails.Signals.Select(signal => new Wire.SignalDocument(signal.Id.Id, signal.Kind.As<Wire.SignalKind>(), [.. signal.Guarded.Select(EndOf)], [.. signal.Observed.Select(EndOf)], signal.IsTwoWay, signal.StandsAt is { } at ? Centimetres(at) : null))],
            [
                .. rails.Stations.Select(station => new Wire.TrainStationDocument(
                    station.Id.Id,
                    station.Name,
                    station.Identifier?.Id,
                    station.Track.Id,
                    Direction(station.Facing),
                    [.. station.Platforms.Select(platform => new Wire.PlatformDocument(platform.Id.Id, platform.Kind.As<Wire.PlatformKind>(), platform.Track.Id, Direction(platform.Facing), platform.ClassName))],
                    station.ClassName)),
            ],
            [.. rails.BufferStops.Select(stop => new Wire.BufferStopDocument(stop.Id.Id, EndOf(stop.End)))],
            [
                .. rails.Trains.Select(train => new Wire.TrainDocument(
                    train.Id.Id,
                    train.Name,
                    [.. train.Cars.Select(car => new Wire.CarDocument(car.Id.Id, car.Kind.As<Wire.CarKind>(), car.FacesBackwards))],
                    [.. train.Timetable.Select(stop => stop.Id)])),
            ]);
    }

    private static Wire.CurvePointDocument CurvePointOf(SavedCurvePoint point) =>
        new(Rounded(point.Location), Rounded(point.ArriveTangent), Rounded(point.LeaveTangent));

    private static Wire.TrackEndDocument EndOf(TrackEnd end) => new(end.Track.Id, end.Index);

    private static Wire.PositionDocument Direction(PointInMetres direction) => new(direction.X, direction.Y, direction.Z);

    private static Wire.PositionDocument Rounded(SavedPosition position) =>
        new(Math.Round(position.X, DecimalsOfACentimetreFraction), Math.Round(position.Y, DecimalsOfACentimetreFraction), Math.Round(position.Z, DecimalsOfACentimetreFraction));

    internal static Wire.CurvePointDocument CurvePointOf(CurvePoint point) =>
        new(Centimetres(point.Location), Centimetres(point.ArriveTangent), Centimetres(point.LeaveTangent));

    internal static Wire.PositionDocument Centimetres(PointInMetres point) => new(
        Math.Round(point.X * PointInMetres.CentimetresPerMetre, DecimalsOfACentimetreFraction),
        Math.Round(point.Y * PointInMetres.CentimetresPerMetre, DecimalsOfACentimetreFraction),
        Math.Round(point.Z * PointInMetres.CentimetresPerMetre, DecimalsOfACentimetreFraction));
}
