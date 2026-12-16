using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal static class SnapshotToRailsDocument
{
    extension(Wire.RailsDocument)
    {
        public static Wire.RailsDocument From(SnapshotDocument snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return new Wire.RailsDocument(Wire.RailsDocument.CurrentVersion, snapshot.Rails is { } rails ? LayoutOf(rails) : null);
        }
    }

    private static Wire.RailLayoutDocument LayoutOf(RailsDocument rails) => new(
        [.. rails.Tracks.Select(track => new Wire.TrackDocument(track.Id, [.. track.Curve.Select(CurvePointOf)]))],
        [.. rails.Joins.Select(join => new Wire.TrackJoinDocument(EndOf(join.A), EndOf(join.B)))],
        rails.Signals?.Select(signal => new Wire.SignalDocument(
            signal.Id,
            signal.Kind.As<Wire.SignalKind>(),
            [.. signal.Guarded.Select(EndOf)],
            [.. signal.Observed.Select(EndOf)],
            signal.TwoWay,
            signal.At is { } at ? PositionOf(at) : null)).ToList(),
        rails.Stations?.Select(station => new Wire.TrainStationDocument(
            station.Id,
            station.Name,
            station.Identifier,
            station.Track,
            PositionOf(station.Facing),
            [.. station.Platforms.Select(platform => new Wire.PlatformDocument(platform.Id, platform.Kind.As<Wire.PlatformKind>(), platform.Track, PositionOf(platform.Facing)))])).ToList(),
        rails.BufferStops?.Select(stop => new Wire.BufferStopDocument(stop.Id, EndOf(stop.End))).ToList(),
        rails.Trains?.Select(train => new Wire.TrainDocument(
            train.Id,
            train.Name,
            [.. train.Vehicles.Select(vehicle => new Wire.VehicleDocument(vehicle.Id, vehicle.Kind.As<Wire.VehicleKind>(), vehicle.FacesBackwards))],
            train.Timetable)).ToList());

    private static Wire.CurvePointDocument CurvePointOf(CurvePointDocument point) =>
        new(PositionOf(point.Location), PositionOf(point.ArriveTangent), PositionOf(point.LeaveTangent));

    private static Wire.TrackEndDocument EndOf(TrackEndDocument end) => new(end.Track, end.Index);

    private static Wire.PositionDocument PositionOf(PositionDocument position) => new(position.X, position.Y, position.Z);
}
