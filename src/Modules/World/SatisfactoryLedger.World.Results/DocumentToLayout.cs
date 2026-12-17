using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

internal static class DocumentToLayout
{
    public static RailLayout LayoutOf(Wire.RailLayoutDocument rails) => new(
        [
            .. rails.Tracks.Select(track => new Track(
                BuildableId.Of(track.Id),
                [.. track.Curve.Select(point => new CurvePoint(Metres(point.Location), Metres(point.ArriveTangent), Metres(point.LeaveTangent)))])),
        ],
        [.. rails.Joins.Select(join => new TrackJoin(EndOf(join.A), EndOf(join.B)))],
        [
            .. (rails.Signals ?? []).Select(signal => new Signal(
                BuildableId.Of(signal.Id),
                signal.Kind.As<SignalKind>(),
                [.. signal.Guarded.Select(EndOf)],
                [.. signal.Observed.Select(EndOf)],
                signal.TwoWay)
            {
                StandsAt = signal.At is { } at ? Metres(at) : null,
            }),
        ],
        [
            .. (rails.Stations ?? []).Select(station => new TrainStation(
                BuildableId.Of(station.Id),
                station.Name,
                BuildableId.Of(station.Track),
                UnitVector(station.Facing),
                [
                    .. station.Platforms.Select(platform => new Platform(
                        BuildableId.Of(platform.Id),
                        platform.Kind.As<PlatformKind>(),
                        BuildableId.Of(platform.Track),
                        UnitVector(platform.Facing))
                    {
                        ClassName = platform.ClassName,
                    }),
                ])
            {
                Identifier = station.Identifier is { } identifier ? BuildableId.Of(identifier) : null,
                ClassName = station.ClassName,
            }),
        ],
        [.. (rails.BufferStops ?? []).Select(stop => new BufferStop(BuildableId.Of(stop.Id), EndOf(stop.End)))],
        [
            .. (rails.Trains ?? []).Select(train => new Train(
                BuildableId.Of(train.Id),
                train.Name,
                [.. train.Vehicles.Select(vehicle => new Vehicle(BuildableId.Of(vehicle.Id), vehicle.Kind.As<VehicleKind>(), vehicle.FacesBackwards))],
                [.. train.Timetable.Select(BuildableId.Of)])),
        ]);

    private static PointInMetres UnitVector(Wire.PositionDocument direction) => new(direction.X, direction.Y, direction.Z);

    private static TrackEnd EndOf(Wire.TrackEndDocument end) => new(BuildableId.Of(end.Track), end.Index);

    private static PointInMetres Metres(Wire.PositionDocument position) =>
        new(position.X / PointInMetres.CentimetresPerMetre, position.Y / PointInMetres.CentimetresPerMetre, position.Z / PointInMetres.CentimetresPerMetre);
}
