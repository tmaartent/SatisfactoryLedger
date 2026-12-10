using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record RailsDocument(
    IReadOnlyList<TrackDocument> Tracks,
    IReadOnlyList<TrackJoinDocument> Joins,
    IReadOnlyList<SignalDocument>? Signals = null,
    IReadOnlyList<TrainStationDocument>? Stations = null,
    IReadOnlyList<BufferStopDocument>? BufferStops = null,
    IReadOnlyList<TrainDocument>? Trains = null)
{
    public static RailsDocument From(SavedRails rails) => new(
        [.. rails.Tracks.Select(track => new TrackDocument(track.Id.Id, [.. track.Curve.Select(CurvePointDocument.From)]))],
        [.. rails.Joins.Select(join => new TrackJoinDocument(EndOf(join.A), EndOf(join.B)))],
        [.. rails.Signals.Select(signal => new SignalDocument(signal.Id.Id, signal.Kind, [.. signal.Guarded.Select(EndOf)], [.. signal.Observed.Select(EndOf)], signal.IsTwoWay, Centimetres(signal.StandsAt)))],
        [
            .. rails.Stations.Select(station => new TrainStationDocument(
                station.Id.Id,
                station.Name,
                station.Identifier?.Id,
                station.Track.Id,
                Direction(station.Facing),
                [.. station.Platforms.Select(platform => new PlatformDocument(platform.Id.Id, platform.Kind, platform.Track.Id, Direction(platform.Facing)))])),
        ],
        [.. rails.BufferStops.Select(stop => new BufferStopDocument(stop.Id.Id, EndOf(stop.End)))],
        [
            .. rails.Trains.Select(train => new TrainDocument(
                train.Id.Id,
                train.Name,
                [.. train.Vehicles.Select(vehicle => new VehicleDocument(vehicle.Id.Id, vehicle.Kind, vehicle.FacesBackwards))],
                [.. train.Timetable.Select(stop => stop.Id)])),
        ]);

    private static TrackEndDocument EndOf(TrackEnd end) => new(end.Track.Id, end.Index);

    private static PositionDocument Direction(PointInMetres direction) => new(direction.X, direction.Y, direction.Z);

    private static PositionDocument? Centimetres(PointInMetres? at) =>
        at is null ? null : new PositionDocument(Math.Round(at.X * 100, 2), Math.Round(at.Y * 100, 2), Math.Round(at.Z * 100, 2));
}
